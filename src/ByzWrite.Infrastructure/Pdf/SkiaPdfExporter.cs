using System.Text;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.Layout.Contracts;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Pdf;

/// <summary>
/// Cancellable, atomic vector PDF exporter that draws finalized <see cref="LayoutSnapshot"/>
/// display lists directly through <see cref="SkiaDisplayListRenderer.DrawPage"/> under ADR-003.
/// </summary>
public sealed class SkiaPdfExporter : IPdfExporter
{
    private static readonly PageRenderOptions PdfPageRenderOptions = new(
        ClearBackground: true,
        BackgroundColorHex: "#FFFFFF",
        DrawPageBorder: false,
        DrawContentMarginGuide: false,
        DrawBaselineGuides: false,
        FailOnMissingImage: true);

    private static readonly byte[] PdfHeaderBytes = "%PDF-"u8.ToArray();
    private static readonly byte[] PdfEofBytes = "%%EOF"u8.ToArray();

    private readonly SkiaDisplayListRenderer _renderer;
    private readonly IDocumentResourcePreflightService _preflightService;
    private readonly ILoadedFontProvider _fontProvider;
    private readonly IOperationLogger _operationLogger;
    private readonly IAtomicFileCommitter _fileCommitter;

    public SkiaPdfExporter(
        SkiaDisplayListRenderer renderer,
        IDocumentResourcePreflightService preflightService,
        ILoadedFontProvider fontProvider,
        IOperationLogger operationLogger,
        IAtomicFileCommitter? fileCommitter = null)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(preflightService);
        ArgumentNullException.ThrowIfNull(fontProvider);
        ArgumentNullException.ThrowIfNull(operationLogger);

        _renderer = renderer;
        _preflightService = preflightService;
        _fontProvider = fontProvider;
        _operationLogger = operationLogger;
        _fileCommitter = fileCommitter ?? LocalAtomicFileCommitter.Instance;
    }

    public Task<Result<Unit, Diagnostic>> ExportAsync(
        LayoutSnapshot layout,
        PdfExportOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(options);

        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(options.OutputPath))
        {
            return Task.FromResult(Result.Fail<Unit>(
                DiagnosticCodes.ExportIoError,
                "PDF export output path cannot be empty."));
        }

        string fullPath;
        string? directory;
        try
        {
            fullPath = Path.GetFullPath(options.OutputPath);
            directory = Path.GetDirectoryName(fullPath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return Task.FromResult(Result.Fail<Unit>(
                DiagnosticCodes.ExportIoError,
                $"Invalid PDF export output path: {ex.Message}"));
        }

        if (string.IsNullOrWhiteSpace(directory))
        {
            return Task.FromResult(Result.Fail<Unit>(
                DiagnosticCodes.ExportIoError,
                "Cannot resolve target directory for PDF export output path."));
        }

        return Task.Run(
            () => ExportCore(layout, options, fullPath, directory, cancellationToken),
            cancellationToken);
    }

    private Result<Unit, Diagnostic> ExportCore(
        LayoutSnapshot layout,
        PdfExportOptions options,
        string fullPath,
        string directory,
        CancellationToken cancellationToken)
    {
        const string opName = "Pdf.Export";
        var opId = _operationLogger.BeginOperation(opName);
        var decodedImages = new Dictionary<AssetId, SKImage>();
        string? tempPath = null;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            // 1. Validate layout, fonts (including ADR-003 licensing/OS/2), and asset hashes before touching disk.
            var preflightResult = _preflightService.ValidateForPdfExport(layout, options);
            if (preflightResult.IsFailure)
            {
                _operationLogger.LogDiagnostic(opId, opName, preflightResult.Error);
                return Result.Fail<Unit>(preflightResult.Error);
            }

            var preflightPlan = preflightResult.Value;

            // 2. Verify every rendered font handle resolves cleanly before writing.
            var fontCheck = ValidateRenderedFontHandles(layout, cancellationToken);
            if (fontCheck.IsFailure)
            {
                _operationLogger.LogDiagnostic(opId, opName, fontCheck.Error);
                return fontCheck;
            }

            // 3. Pre-decode all referenced images before writing so corrupt payloads fail cleanly.
            var imageCheck = PreDecodeReferencedImages(layout, options.Assets, decodedImages, cancellationToken);
            if (imageCheck.IsFailure)
            {
                _operationLogger.LogDiagnostic(opId, opName, imageCheck.Error);
                return imageCheck;
            }

            cancellationToken.ThrowIfCancellationRequested();

            tempPath = Path.Combine(directory, $"{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

            var metadata = new SKDocumentPdfMetadata
            {
                Title = string.IsNullOrWhiteSpace(options.Title) ? null : options.Title,
                Author = string.IsNullOrWhiteSpace(options.Author) ? null : options.Author,
                Creator = "ByzWrite",
                Producer = "ByzWrite Vector PDF Exporter (SkiaSharp)",
                Creation = DateTime.UtcNow,
                Modified = DateTime.UtcNow,
            };

            // 4. Stream vector PDF to same-directory temp file; close SKDocument before flushing/closing stream.
            using (var stream = _fileCommitter.CreateTempWriteStream(tempPath))
            {
                using (var pdfDoc = SKDocument.CreatePdf(stream, metadata))
                {
                    if (pdfDoc is null)
                    {
                        var diag = Diagnostic.Error(
                            DiagnosticCodes.ExportIoError,
                            "Failed to initialize SkiaSharp PDF document writer.");
                        _operationLogger.LogDiagnostic(opId, opName, diag);
                        return Result.Fail<Unit>(diag);
                    }

                    var completed = false;
                    try
                    {
                        for (var i = 0; i < layout.Pages.Length; i++)
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            var page = layout.Pages[i];
                            var pageCanvas = pdfDoc.BeginPage((float)page.SizePt.Width, (float)page.SizePt.Height);
                            var drawResult = _renderer.DrawPage(
                                pageCanvas,
                                page,
                                PdfPageRenderOptions,
                                id => decodedImages.TryGetValue(id, out var img) ? img : null,
                                preflightPlan.GetPolicyForFont,
                                cancellationToken);

                            if (drawResult.IsFailure)
                            {
                                pdfDoc.Abort();
                                _operationLogger.LogDiagnostic(opId, opName, drawResult.Error);
                                return drawResult;
                            }

                            pdfDoc.EndPage();
                        }

                        cancellationToken.ThrowIfCancellationRequested();
                        pdfDoc.Close();
                        completed = true;
                    }
                    finally
                    {
                        if (!completed)
                        {
                            pdfDoc.Abort();
                        }
                    }
                }

                if (stream is FileStream fs)
                {
                    fs.Flush(flushToDisk: true);
                }
                else
                {
                    stream.Flush();
                }
            }

            // 5. Verify written temp file has valid PDF header and EOF marker before atomic replacement.
            var verifyResult = VerifyPdfStructure(tempPath);
            if (verifyResult.IsFailure)
            {
                _fileCommitter.DeleteIfExists(tempPath);
                _operationLogger.LogDiagnostic(opId, opName, verifyResult.Error);
                return verifyResult;
            }

            cancellationToken.ThrowIfCancellationRequested();

            // 6. Atomically publish completed output.
            _fileCommitter.ReplaceFile(tempPath, fullPath);
            tempPath = null;

            _operationLogger.CompleteOperation(opId, opName);
            return Result.Ok(Unit.Value);
        }
        catch (OperationCanceledException)
        {
            if (tempPath is not null)
            {
                _fileCommitter.DeleteIfExists(tempPath);
            }

            _operationLogger.CompleteOperation(opId, opName);
            throw;
        }
        catch (IOException ex)
        {
            if (tempPath is not null)
            {
                _fileCommitter.DeleteIfExists(tempPath);
            }

            _operationLogger.LogError(opId, opName, DiagnosticCodes.ExportIoError, ex);
            return Result.Fail<Unit>(
                DiagnosticCodes.ExportIoError,
                $"Failed to write PDF output file: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            if (tempPath is not null)
            {
                _fileCommitter.DeleteIfExists(tempPath);
            }

            _operationLogger.LogError(opId, opName, DiagnosticCodes.ExportIoError, ex);
            return Result.Fail<Unit>(
                DiagnosticCodes.ExportIoError,
                $"Access denied while writing PDF output file: {ex.Message}");
        }
        catch (NotSupportedException ex)
        {
            if (tempPath is not null)
            {
                _fileCommitter.DeleteIfExists(tempPath);
            }

            _operationLogger.LogError(opId, opName, DiagnosticCodes.ExportIoError, ex);
            return Result.Fail<Unit>(
                DiagnosticCodes.ExportIoError,
                $"Unsupported path while writing PDF output file: {ex.Message}");
        }
        finally
        {
            foreach (var image in decodedImages.Values)
            {
                image.Dispose();
            }

            decodedImages.Clear();
            if (tempPath is not null)
            {
                _fileCommitter.DeleteIfExists(tempPath);
            }
        }
    }

    private Result<Unit, Diagnostic> ValidateRenderedFontHandles(
        LayoutSnapshot layout,
        CancellationToken cancellationToken)
    {
        var checkedFonts = new HashSet<string>(StringComparer.Ordinal);

        Result<Unit, Diagnostic> CheckLine(LineLayout line)
        {
            for (var r = 0; r < line.GlyphRuns.Length; r++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var run = line.GlyphRuns[r];
                if (run.Glyphs.IsEmpty)
                {
                    continue;
                }

                var key = string.IsNullOrWhiteSpace(run.Font.SubFontId)
                    ? PdfExportPreflightResult.BuildTextFontKey(run.Font.FontFamily, run.Font.IsBold, run.Font.IsItalic)
                    : PdfExportPreflightResult.BuildMusicFontKey(run.Font.SubFontId, run.Font.FontFamily);

                if (!checkedFonts.Add(key))
                {
                    continue;
                }

                var handleResult = _fontProvider.ResolveLoadedFont(run.Font);
                if (handleResult.IsFailure)
                {
                    return Result.Fail<Unit>(
                        DiagnosticCodes.ExportBlockedMissingFont,
                        $"PDF export blocked because font handle could not be resolved: {handleResult.Error.Message}",
                        run.Font.SubFontId ?? run.Font.FontFamily);
                }
            }

            return Result.Ok(Unit.Value);
        }

        for (var p = 0; p < layout.Pages.Length; p++)
        {
            var page = layout.Pages[p];
            for (var i = 0; i < page.Lines.Length; i++)
            {
                var lineResult = CheckLine(page.Lines[i]);
                if (lineResult.IsFailure)
                {
                    return lineResult;
                }
            }

            for (var i = 0; i < page.Furniture.Length; i++)
            {
                var lineResult = CheckLine(page.Furniture[i].Line);
                if (lineResult.IsFailure)
                {
                    return lineResult;
                }
            }
        }

        return Result.Ok(Unit.Value);
    }

    private static Result<Unit, Diagnostic> PreDecodeReferencedImages(
        LayoutSnapshot layout,
        System.Collections.Immutable.ImmutableArray<ProjectAssetPayload> assets,
        Dictionary<AssetId, SKImage> decodedImages,
        CancellationToken cancellationToken)
    {
        var payloadsById = new Dictionary<AssetId, ProjectAssetPayload>();
        if (!assets.IsDefaultOrEmpty)
        {
            foreach (var payload in assets)
            {
                payloadsById[payload.AssetId] = payload;
            }
        }

        for (var p = 0; p < layout.Pages.Length; p++)
        {
            var images = layout.Pages[p].Images;
            for (var i = 0; i < images.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var assetId = images[i].AssetId;
                if (decodedImages.ContainsKey(assetId))
                {
                    continue;
                }

                if (!payloadsById.TryGetValue(assetId, out var payload) || payload.Content.IsDefaultOrEmpty)
                {
                    return Result.Fail<Unit>(
                        DiagnosticCodes.ExportBlockedMissingAsset,
                        $"PDF export blocked because image asset '{assetId.Value}' is missing.",
                        assetId.Value);
                }

                using var data = SKData.CreateCopy(payload.Content.AsSpan());
                var skImage = SKImage.FromEncodedData(data);
                if (skImage is null || skImage.Width <= 0 || skImage.Height <= 0)
                {
                    skImage?.Dispose();
                    return Result.Fail<Unit>(
                        DiagnosticCodes.ExportBlockedMissingAsset,
                        $"PDF export blocked because image asset '{assetId.Value}' could not be decoded.",
                        assetId.Value);
                }

                decodedImages[assetId] = skImage;
            }
        }

        return Result.Ok(Unit.Value);
    }

    private Result<Unit, Diagnostic> VerifyPdfStructure(string tempPath)
    {
        using var verifyStream = _fileCommitter.OpenReadStream(tempPath);
        if (verifyStream.Length < PdfHeaderBytes.Length + PdfEofBytes.Length)
        {
            return Result.Fail<Unit>(
                DiagnosticCodes.ExportIoError,
                "Generated PDF file is unexpectedly small or empty.");
        }

        var header = new byte[PdfHeaderBytes.Length];
        var headerRead = ReadExactPrefix(verifyStream, header);
        if (headerRead < PdfHeaderBytes.Length || !header.AsSpan().SequenceEqual(PdfHeaderBytes))
        {
            return Result.Fail<Unit>(
                DiagnosticCodes.ExportIoError,
                "Generated PDF file is missing a valid %PDF- header.");
        }

        var tailLen = (int)Math.Min(1024L, verifyStream.Length);
        verifyStream.Seek(-tailLen, SeekOrigin.End);
        var tail = new byte[tailLen];
        var tailRead = ReadExactPrefix(verifyStream, tail);
        var tailSpan = tail.AsSpan(0, tailRead);

        if (tailSpan.IndexOf(PdfEofBytes) < 0)
        {
            var tailText = Encoding.ASCII.GetString(tailSpan);
            if (!tailText.Contains("%%EOF", StringComparison.Ordinal))
            {
                return Result.Fail<Unit>(
                    DiagnosticCodes.ExportIoError,
                    "Generated PDF file is missing a valid %%EOF trailer.");
            }
        }

        return Result.Ok(Unit.Value);
    }

    private static int ReadExactPrefix(Stream stream, byte[] buffer)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = stream.Read(buffer, total, buffer.Length - total);
            if (read <= 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }
}
