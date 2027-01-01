using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using ByzWrite.Application.Contracts;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;

namespace ByzWrite.Infrastructure.Recognition.Specialized;

/// <summary>
/// Pure .NET 10 + SkiaSharp + HarfBuzzSharp offline specialized Byzantine chant recognition provider.
/// Requires no Python runtime, performs zero network I/O ($0.00 cost), and accepts all
/// <see cref="OnlineTransferEligibility"/> classifications including <c>LocalOnlyPrivate</c>.
/// </summary>
public sealed class SpecializedLocalTranscriptionProvider : IInstrumentedTranscriptionProvider
{
    private readonly NotationCatalog _catalog;
    private readonly SpecializedPipelineOptions _options;
    private readonly SyntheticGlyphTemplateBank _templateBank;
    private readonly ByzantineSymbolClassifier _classifier;
    private readonly AccentsPreservingLyricOcr _lyricOcr;

    public SpecializedLocalTranscriptionProvider(
        NotationCatalog catalog,
        NotationFontProfile fontProfile,
        ILoadedFontProvider fontProvider,
        SpecializedPipelineOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(fontProfile);
        ArgumentNullException.ThrowIfNull(fontProvider);

        _catalog = catalog;
        _options = options ?? new SpecializedPipelineOptions();
        _templateBank = SyntheticGlyphTemplateBank.Build(catalog, fontProfile, fontProvider, _options.TextFontFamily);
        _classifier = new ByzantineSymbolClassifier(_templateBank);
        _lyricOcr = new AccentsPreservingLyricOcr(_templateBank);
    }

    public SpecializedPipelineOptions Options => _options;

    public int NotationTemplateCount => _templateBank.NotationTemplates.Length;

    public int TextTemplateCount => _templateBank.TextTemplates.Length;

    public Task<Result<TranscriptionProposal, Diagnostic>> RecognizeAsync(
        TranscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = ExecuteLocal(request, cancellationToken);
        if (result.IsSuccess && result.Proposal is not null)
        {
            return Task.FromResult(Result.Ok(result.Proposal));
        }

        var error = result.Diagnostics.FirstOrDefault(static d => d.Severity == DiagnosticSeverity.Error)
            ?? Diagnostic.Error(DiagnosticCodes.SpecializedPipelineFailed, "Specialized local recognition failed.");
        return Task.FromResult(Result.Fail<TranscriptionProposal>(error));
    }

    public Task<TranscriptionExecutionResult> RecognizeWithTelemetryAsync(
        TranscriptionRequest request,
        OnlineTransferEligibility transferEligibility,
        CancellationToken cancellationToken = default)
    {
        _ = transferEligibility; // 100% local offline execution: all ADR-004 classes are permitted.
        return Task.FromResult(ExecuteLocal(request, cancellationToken));
    }

    private TranscriptionExecutionResult ExecuteLocal(
        TranscriptionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var sw = Stopwatch.StartNew();
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        byte[] imageBytes;
        try
        {
            imageBytes = Convert.FromBase64String(request.ImageBase64);
        }
        catch (FormatException)
        {
            sw.Stop();
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.SpecializedImageDecodeFailed,
                "Input imageBase64 could not be decoded as valid base64."));
            return BuildFailureResult(sw.Elapsed.TotalMilliseconds, diagnostics.ToImmutable());
        }

        var mask = ByzantineRegionSegmenter.DecodeMask(imageBytes, _options.EnableColorSeparation);
        if (mask is null)
        {
            sw.Stop();
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.SpecializedImageDecodeFailed,
                "Input image bytes could not be decoded by SkiaSharp."));
            return BuildFailureResult(sw.Elapsed.TotalMilliseconds, diagnostics.ToImmutable());
        }

        cancellationToken.ThrowIfCancellationRequested();

        var lines = ByzantineRegionSegmenter.SegmentLines(
            mask,
            _options.EnableColorSeparation,
            _options.EnableStructureConstraints,
            _options.MaxDetectedLines,
            _options.MaxComponentsPerImage);

        var resolvedLines = ImmutableArray.CreateBuilder<(int LineIndex, ImmutableArray<ResolvedClusterCandidate> Clusters, ImmutableArray<ResolvedMartyriaCandidate> Martyrias, ImmutableArray<TranscriptionUnknown> Unknowns)>(lines.Length);

        foreach (var line in lines)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!line.SuppressedRubricRuns.IsEmpty)
            {
                diagnostics.Add(Diagnostic.Info(
                    DiagnosticCodes.SpecializedLowConfidenceUnknown,
                    string.Create(CultureInfo.InvariantCulture, $"Line {line.LineIndex}: suppressed {line.SuppressedRubricRuns.Length} inline free-text rubric run(s)."),
                    _options.PipelineId));
            }

            var resolved = ClusterAttachmentResolver.ResolveLine(
                mask,
                line,
                _classifier,
                _catalog,
                _options.EnableColorSeparation,
                _options.EnableAttachmentStage,
                _options.EnableStructureConstraints,
                _options.UnknownConfidenceThreshold);

            var clusters = _options.EnableLyricOcr
                ? _lyricOcr.AssignLyricsToClusters(mask, line, resolved.Clusters, request.Languages)
                : resolved.Clusters;

            resolvedLines.Add((line.LineIndex, clusters, resolved.Martyrias, resolved.Unknowns));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var (proposal, isCatalogValid, catalogDiagnostics) = StructureProposalAssembler.Assemble(
            request,
            _options.PipelineId,
            _options.ModelId,
            _catalog,
            resolvedLines.ToImmutable(),
            diagnostics.ToImmutable(),
            _options.EnableStructureConstraints);

        // Verify wire-schema contract round-trip explicitly (distinct from catalog & musical correctness).
        var proposalJson = TranscriptionJsonCodec.SerializeProposal(proposal);
        var wireCheck = TranscriptionJsonCodec.DeserializeProposal(proposalJson);
        var isSchemaValid = wireCheck.IsSuccess;

        sw.Stop();

        var metadata = new TranscriptionExecutionMetadata(
            _options.PipelineId,
            _options.ModelId,
            resolvedModelVersion: "v1.0.0-dotnet-local",
            providerResponseId: null,
            promptVersion: "n/a-local-omr",
            structuredOutputSchemaVersion: ContractVersions.TranscriptionContractVersion,
            attemptCount: 1,
            retryCount: 0,
            elapsedMs: sw.Elapsed.TotalMilliseconds,
            httpStatusCode: null,
            tokenUsage: null,
            estimatedCostUsd: 0m,
            isSchemaValid: isSchemaValid,
            isCatalogValid: isCatalogValid,
            catalogValidationDiagnostics: catalogDiagnostics);

        var outDiagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        outDiagnostics.AddRange(diagnostics);
        if (!isSchemaValid)
        {
            outDiagnostics.AddRange(wireCheck.Error);
        }

        return new TranscriptionExecutionResult(proposal, metadata, outDiagnostics.ToImmutable());
    }

    private TranscriptionExecutionResult BuildFailureResult(double elapsedMs, ImmutableArray<Diagnostic> diagnostics)
    {
        var metadata = new TranscriptionExecutionMetadata(
            _options.PipelineId,
            _options.ModelId,
            resolvedModelVersion: "v1.0.0-dotnet-local",
            providerResponseId: null,
            promptVersion: "n/a-local-omr",
            structuredOutputSchemaVersion: ContractVersions.TranscriptionContractVersion,
            attemptCount: 1,
            retryCount: 0,
            elapsedMs: elapsedMs,
            httpStatusCode: null,
            tokenUsage: null,
            estimatedCostUsd: 0m,
            isSchemaValid: false,
            isCatalogValid: false);

        return new TranscriptionExecutionResult(null, metadata, diagnostics);
    }
}
