using ByzWrite.Core.Contracts;

namespace ByzWrite.Application.Contracts;

public sealed record SpecializedPipelineOptions
{
    public SpecializedPipelineOptions(
        string pipelineId = "local-specialized-omr-v1",
        string modelId = "ez-template-structural-ocr-v1",
        string fontProfileId = "ez-psaltica",
        string textFontFamily = "Noto Serif",
        bool enableColorSeparation = true,
        bool enableAttachmentStage = true,
        bool enableLyricOcr = true,
        bool enableStructureConstraints = true,
        double unknownConfidenceThreshold = 0.55,
        int maxDetectedLines = 32,
        int maxComponentsPerImage = 1200)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pipelineId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(fontProfileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(textFontFamily);

        if (!double.IsFinite(unknownConfidenceThreshold) || unknownConfidenceThreshold is < 0.0 or > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(unknownConfidenceThreshold),
                unknownConfidenceThreshold,
                "Threshold must be finite and within [0, 1].");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(maxDetectedLines, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxComponentsPerImage, 1);

        PipelineId = pipelineId.Trim();
        ModelId = modelId.Trim();
        FontProfileId = fontProfileId.Trim();
        TextFontFamily = textFontFamily.Trim();
        EnableColorSeparation = enableColorSeparation;
        EnableAttachmentStage = enableAttachmentStage;
        EnableLyricOcr = enableLyricOcr;
        EnableStructureConstraints = enableStructureConstraints;
        UnknownConfidenceThreshold = unknownConfidenceThreshold;
        MaxDetectedLines = maxDetectedLines;
        MaxComponentsPerImage = maxComponentsPerImage;
    }

    public string PipelineId { get; init; }

    public string ModelId { get; init; }

    public string FontProfileId { get; init; }

    public string TextFontFamily { get; init; }

    public bool EnableColorSeparation { get; init; }

    public bool EnableAttachmentStage { get; init; }

    public bool EnableLyricOcr { get; init; }

    public bool EnableStructureConstraints { get; init; }

    public double UnknownConfidenceThreshold { get; init; }

    public int MaxDetectedLines { get; init; }

    public int MaxComponentsPerImage { get; init; }

    public SpecializedPipelineConfigSnapshot ToSanitizedSnapshot(string notationCatalogVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(notationCatalogVersion);

        return new SpecializedPipelineConfigSnapshot(
            PipelineId,
            ModelId,
            "DotNet10-SkiaSharp-Local-NoPython",
            FontProfileId,
            TextFontFamily,
            ContractVersions.TranscriptionContractVersion,
            notationCatalogVersion,
            EnableColorSeparation,
            EnableAttachmentStage,
            EnableLyricOcr,
            EnableStructureConstraints,
            UnknownConfidenceThreshold);
    }
}
