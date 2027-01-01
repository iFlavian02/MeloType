namespace ByzWrite.Core.Contracts;

public enum SchemaVersionClassification
{
    Invalid = 0,
    LegacyMigratable = 1,
    LegacyUnsupported = 2,
    Supported = 3,
    Future = 4,
}

/// <summary>
/// Independently versioned contract identifiers for document, catalog, font profile, and AI schemas.
/// </summary>
public static class ContractVersions
{
    public const string BookDocumentSchemaVersion = "1.0.0";
    public const string ProjectPackageFormatVersion = "1.0.0";
    public const string LegacyProjectPackageFormatVersion09 = "0.9.0";
    public const string LegacyBookDocumentSchemaVersion09 = "0.9.0";
    public const string TranscriptionContractVersion = "1.0.0";
    public const string NotationCatalogSchemaVersion = "1.0.0";
    public const string NotationFontProfileSchemaVersion = "1.0.0";
    public const string RecoveryMetadataSchemaVersion = "1.0.0";
    public const string RecognitionCorpusSchemaVersion = "1.0.0";
    public const string RecognitionGroundTruthSchemaVersion = "1.0.0";
    public const string RecognitionBaselineRunSchemaVersion = "1.0.0";
    public const string RecognitionSpecializedExperimentSchemaVersion = "1.0.0";
    public const string RecognitionComparisonReportSchemaVersion = "1.0.0";
    public const string RecognitionUtilityStudySchemaVersion = "1.0.0";

    public static readonly SemanticVersion CurrentProjectPackageVersion = new(1, 0, 0);
    public static readonly SemanticVersion CurrentBookDocumentVersion = new(1, 0, 0);
    public static readonly SemanticVersion LegacyVersion09 = new(0, 9, 0);

    public static bool IsMajorSupported(string? version, int supportedMajor)
    {
        return SemanticVersion.TryParse(version, out var parsed) && parsed.Major == supportedMajor;
    }

    public static SchemaVersionClassification ClassifyPackageVersion(string? rawVersion)
        => ClassifyV1ContractVersion(rawVersion);

    public static SchemaVersionClassification ClassifyDocumentVersion(string? rawVersion)
        => ClassifyV1ContractVersion(rawVersion);

    public static SchemaVersionClassification ClassifyRecoveryMetadataVersion(string? rawVersion)
        => ClassifyV1ContractVersion(rawVersion);

    public static SchemaVersionClassification ClassifyRecognitionCorpusVersion(string? rawVersion)
        => ClassifyV1ContractVersion(rawVersion);

    public static SchemaVersionClassification ClassifyRecognitionGroundTruthVersion(string? rawVersion)
        => ClassifyV1ContractVersion(rawVersion);

    public static SchemaVersionClassification ClassifyRecognitionBaselineRunVersion(string? rawVersion)
        => ClassifyV1ContractVersion(rawVersion);

    public static SchemaVersionClassification ClassifyRecognitionSpecializedExperimentVersion(string? rawVersion)
        => ClassifyV1ContractVersion(rawVersion);

    public static SchemaVersionClassification ClassifyRecognitionComparisonReportVersion(string? rawVersion)
        => ClassifyV1ContractVersion(rawVersion);

    public static SchemaVersionClassification ClassifyRecognitionUtilityStudyVersion(string? rawVersion)
        => ClassifyV1ContractVersion(rawVersion);

    private static SchemaVersionClassification ClassifyV1ContractVersion(string? rawVersion)
    {
        if (!SemanticVersion.TryParse(rawVersion, out var parsed))
        {
            return SchemaVersionClassification.Invalid;
        }

        if (parsed.Major > 1 || (parsed.Major == 1 && parsed.Minor > 0))
        {
            return SchemaVersionClassification.Future;
        }

        if (parsed.Major == 1 && parsed.Minor == 0)
        {
            return SchemaVersionClassification.Supported;
        }

        return parsed == LegacyVersion09
            ? SchemaVersionClassification.LegacyMigratable
            : SchemaVersionClassification.LegacyUnsupported;
    }
}
