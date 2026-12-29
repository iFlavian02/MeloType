using System.Collections.Immutable;
using System.Runtime.Versioning;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using PDFtoImage;
using PDFtoImage.Exceptions;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Pdf;

/// <summary>
/// Thread-safe <see cref="IPdfRasterizer"/> adapter backed by <c>PDFtoImage 5.2.1</c> (PDFium) per ADR-001.
/// Always opens files as streams (never passing file paths to <see cref="Conversion"/>'s Base64 string overloads),
/// serializes PDFium access, renders strictly on demand, and returns sanitized diagnostics.
/// </summary>
public sealed class PdfToImageRasterizer : IPdfRasterizer
{
    public const int MinDpi = 18;
    public const int MaxDpi = 1200;

    private static readonly SemaphoreSlim PdfiumGate = new(1, 1);

    private readonly IOperationLogger _logger;

    public PdfToImageRasterizer(IOperationLogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public async Task<Result<PdfDocumentInfo, Diagnostic>> InspectDocumentAsync(
        string pdfFilePath,
        string? password = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupportedDesktopPlatform())
        {
            return Result.Fail<PdfDocumentInfo>(
                DiagnosticCodes.PdfRasterizationFailed,
                "PDF rasterization is not supported on this platform.");
        }

        var pathValidation = ValidatePdfFilePath(pdfFilePath);
        if (pathValidation.IsFailure)
        {
            return Result.Fail<PdfDocumentInfo>(pathValidation.Error);
        }

        var normalizedPath = pathValidation.Value;
        var opId = _logger.BeginOperation("Pdf.InspectDocument");

        try
        {
            return await Task.Run(async () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                await PdfiumGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    using var stream = OpenReadStream(normalizedPath);
                    if (!OperatingSystem.IsWindows() && !OperatingSystem.IsMacOS() && !OperatingSystem.IsLinux())
                    {
                        return Result.Fail<PdfDocumentInfo>(
                            DiagnosticCodes.PdfRasterizationFailed,
                            "PDF rasterization is not supported on this platform.");
                    }

                    var pageSizes = GetPageSizesPlatformSafe(stream, password);
                    cancellationToken.ThrowIfCancellationRequested();

                    var parsedGeometries = PdfPageGeometryParser.TryParse(stream);
                    var pages = BuildPageMetrics(pageSizes, parsedGeometries);

                    _logger.CompleteOperation(opId, "Pdf.InspectDocument");
                    return Result.Ok(new PdfDocumentInfo(normalizedPath, pages.Length, pages));
                }
                finally
                {
                    PdfiumGate.Release();
                }
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            _logger.CompleteOperation(opId, "Pdf.InspectDocument");
            throw;
        }
        catch (Exception ex)
        {
            var diagnostic = MapPdfException(ex, normalizedPath);
            _logger.LogDiagnostic(opId, "Pdf.InspectDocument", diagnostic);
            return Result.Fail<PdfDocumentInfo>(diagnostic);
        }
    }

    public async Task<Result<RasterizedPageResult, Diagnostic>> RasterizePageAsync(
        string pdfFilePath,
        int pageIndex,
        int dpi = 150,
        int rotationDegrees = 0,
        string? password = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupportedDesktopPlatform())
        {
            return Result.Fail<RasterizedPageResult>(
                DiagnosticCodes.PdfRasterizationFailed,
                "PDF rasterization is not supported on this platform.");
        }

        if (dpi < MinDpi || dpi > MaxDpi)
        {
            return Result.Fail<RasterizedPageResult>(
                DiagnosticCodes.PdfInvalidRenderOptions,
                $"Render DPI ({dpi}) must be between {MinDpi} and {MaxDpi}.");
        }

        if (rotationDegrees % 90 != 0)
        {
            return Result.Fail<RasterizedPageResult>(
                DiagnosticCodes.PdfInvalidRenderOptions,
                $"Rotation ({rotationDegrees}°) must be a multiple of 90 degrees.");
        }

        if (pageIndex < 0)
        {
            return Result.Fail<RasterizedPageResult>(
                DiagnosticCodes.PdfPageOutOfRange,
                $"Page index {pageIndex} cannot be negative.");
        }

        var pathValidation = ValidatePdfFilePath(pdfFilePath);
        if (pathValidation.IsFailure)
        {
            return Result.Fail<RasterizedPageResult>(pathValidation.Error);
        }

        var normalizedPath = pathValidation.Value;
        var normalizedRotation = PdfPageGeometryParser.NormalizeRotationDegrees(rotationDegrees);
        var pdfRotation = ToPdfRotation(normalizedRotation);
        var opId = _logger.BeginOperation("Pdf.RasterizePage");

        try
        {
            return await Task.Run(async () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                await PdfiumGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    using var stream = OpenReadStream(normalizedPath);
                    if (!OperatingSystem.IsWindows() && !OperatingSystem.IsMacOS() && !OperatingSystem.IsLinux())
                    {
                        return Result.Fail<RasterizedPageResult>(
                            DiagnosticCodes.PdfRasterizationFailed,
                            "PDF rasterization is not supported on this platform.");
                    }

                    var pageCount = GetPageCountPlatformSafe(stream, password);
                    if (pageIndex >= pageCount)
                    {
                        var outOfRange = Diagnostic.Error(
                            DiagnosticCodes.PdfPageOutOfRange,
                            $"Requested page index {pageIndex} is out of range for a {pageCount}-page PDF.");
                        _logger.LogDiagnostic(opId, "Pdf.RasterizePage", outOfRange);
                        return Result.Fail<RasterizedPageResult>(outOfRange);
                    }

                    var displayedSize = GetPageSizePlatformSafe(stream, pageIndex, password);
                    var parsedGeometries = PdfPageGeometryParser.TryParse(stream);
                    var metrics = BuildSinglePageMetrics(pageIndex, displayedSize, parsedGeometries);

                    cancellationToken.ThrowIfCancellationRequested();

                    var renderOptions = new RenderOptions(
                        Dpi: dpi,
                        Rotation: pdfRotation);

                    using var bitmap = RasterizePagePlatformSafe(stream, pageIndex, password, renderOptions);

                    cancellationToken.ThrowIfCancellationRequested();

                    using var image = SKImage.FromBitmap(bitmap);
                    using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
                    if (encoded is null)
                    {
                        var encodeError = Diagnostic.Error(
                            DiagnosticCodes.PdfRasterizationFailed,
                            $"Failed to encode PDF page {pageIndex} to PNG.");
                        _logger.LogDiagnostic(opId, "Pdf.RasterizePage", encodeError);
                        return Result.Fail<RasterizedPageResult>(encodeError);
                    }

                    var pngBytes = ImmutableArray.Create(encoded.ToArray());
                    var result = new RasterizedPageResult(
                        pngBytes,
                        bitmap.Width,
                        bitmap.Height,
                        dpi,
                        normalizedRotation,
                        metrics);

                    _logger.CompleteOperation(opId, "Pdf.RasterizePage");
                    return Result.Ok(result);
                }
                finally
                {
                    PdfiumGate.Release();
                }
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            _logger.CompleteOperation(opId, "Pdf.RasterizePage");
            throw;
        }
        catch (Exception ex)
        {
            var diagnostic = MapPdfException(ex, normalizedPath);
            _logger.LogDiagnostic(opId, "Pdf.RasterizePage", diagnostic);
            return Result.Fail<RasterizedPageResult>(diagnostic);
        }
    }

    private static bool IsSupportedDesktopPlatform()
        => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() || OperatingSystem.IsLinux();

    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    private static System.Drawing.SizeF[] GetPageSizesPlatformSafe(Stream stream, string? password)
        => Conversion.GetPageSizes(stream, leaveOpen: true, password: password).ToArray();

    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    private static int GetPageCountPlatformSafe(Stream stream, string? password)
        => Conversion.GetPageCount(stream, leaveOpen: true, password: password);

    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    private static System.Drawing.SizeF GetPageSizePlatformSafe(Stream stream, int pageIndex, string? password)
        => Conversion.GetPageSize(stream, page: pageIndex, leaveOpen: true, password: password);

    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    private static SKBitmap RasterizePagePlatformSafe(Stream stream, int pageIndex, string? password, RenderOptions renderOptions)
        => Conversion.ToImage(stream, page: pageIndex, leaveOpen: true, password: password, options: renderOptions);

    private static Result<string, Diagnostic> ValidatePdfFilePath(string pdfFilePath)
    {
        if (string.IsNullOrWhiteSpace(pdfFilePath))
        {
            return Result.Fail<string>(
                DiagnosticCodes.PdfFileNotFound,
                "PDF file path cannot be empty.");
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(pdfFilePath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return Result.Fail<string>(
                DiagnosticCodes.PdfAccessDenied,
                "The specified PDF path is invalid or inaccessible.");
        }

        if (Directory.Exists(fullPath))
        {
            return Result.Fail<string>(
                DiagnosticCodes.PdfAccessDenied,
                "The specified PDF path refers to a directory, not a file.");
        }

        if (!File.Exists(fullPath))
        {
            return Result.Fail<string>(
                DiagnosticCodes.PdfFileNotFound,
                "The specified PDF file could not be found.");
        }

        return Result.Ok(fullPath);
    }

    private static FileStream OpenReadStream(string fullPath)
        => new(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);

    private static PdfRotation ToPdfRotation(int normalizedDegrees) => normalizedDegrees switch
    {
        90 => PdfRotation.Rotate90,
        180 => PdfRotation.Rotate180,
        270 => PdfRotation.Rotate270,
        _ => PdfRotation.Rotate0,
    };

    private static ImmutableArray<PdfPageMetrics> BuildPageMetrics(
        System.Drawing.SizeF[] pageSizes,
        ImmutableArray<ParsedPdfPageGeometry>? parsedGeometries)
    {
        var builder = ImmutableArray.CreateBuilder<PdfPageMetrics>(pageSizes.Length);
        for (var i = 0; i < pageSizes.Length; i++)
        {
            builder.Add(BuildSinglePageMetrics(i, pageSizes[i], parsedGeometries));
        }

        return builder.MoveToImmutable();
    }

    private static PdfPageMetrics BuildSinglePageMetrics(
        int pageIndex,
        System.Drawing.SizeF displayedSizePt,
        ImmutableArray<ParsedPdfPageGeometry>? parsedGeometries)
    {
        var displayedWidth = Math.Max(0.0, displayedSizePt.Width);
        var displayedHeight = Math.Max(0.0, displayedSizePt.Height);

        if (parsedGeometries is { } parsed && pageIndex < parsed.Length)
        {
            var g = parsed[pageIndex];
            return new PdfPageMetrics(
                pageIndex,
                g.MediaBoxPt,
                g.CropBoxPt,
                g.IntrinsicRotationDegrees,
                displayedWidth,
                displayedHeight,
                g.HasExplicitCropBox);
        }

        var fallbackBox = new PdfBoxPt(0.0, 0.0, displayedWidth, displayedHeight);
        return new PdfPageMetrics(
            pageIndex,
            fallbackBox,
            fallbackBox,
            IntrinsicRotationDegrees: 0,
            displayedWidth,
            displayedHeight,
            HasExplicitCropBox: false);
    }

    private static Diagnostic MapPdfException(Exception exception, string sourcePath)
    {
        var fileName = Path.GetFileName(sourcePath);
        return exception switch
        {
            PdfPasswordProtectedException => Diagnostic.Error(
                DiagnosticCodes.PdfPasswordProtected,
                $"PDF '{fileName}' is password-protected or encrypted.",
                fileName),
            PdfUnsupportedSecuritySchemeException => Diagnostic.Error(
                DiagnosticCodes.PdfUnsupportedSecurity,
                $"PDF '{fileName}' uses an unsupported security handler.",
                fileName),
            PdfInvalidFormatException => Diagnostic.Error(
                DiagnosticCodes.PdfInvalidFormat,
                $"PDF '{fileName}' is invalid or corrupted.",
                fileName),
            PdfPageNotFoundException => Diagnostic.Error(
                DiagnosticCodes.PdfPageOutOfRange,
                $"Requested page was not found in PDF '{fileName}'.",
                fileName),
            PdfCannotOpenFileException => Diagnostic.Error(
                DiagnosticCodes.PdfAccessDenied,
                $"PDF '{fileName}' could not be opened.",
                fileName),
            UnauthorizedAccessException => Diagnostic.Error(
                DiagnosticCodes.PdfAccessDenied,
                $"Access denied when opening PDF '{fileName}'.",
                fileName),
            FileNotFoundException => Diagnostic.Error(
                DiagnosticCodes.PdfFileNotFound,
                $"PDF '{fileName}' could not be found.",
                fileName),
            DirectoryNotFoundException => Diagnostic.Error(
                DiagnosticCodes.PdfFileNotFound,
                $"Directory for PDF '{fileName}' could not be found.",
                fileName),
            IOException => Diagnostic.Error(
                DiagnosticCodes.PdfAccessDenied,
                $"I/O error while reading PDF '{fileName}'.",
                fileName),
            PdfException => Diagnostic.Error(
                DiagnosticCodes.PdfRasterizationFailed,
                $"Failed to process PDF '{fileName}'.",
                fileName),
            _ => Diagnostic.Error(
                DiagnosticCodes.PdfRasterizationFailed,
                $"Unexpected error while processing PDF '{fileName}'.",
                fileName),
        };
    }
}
