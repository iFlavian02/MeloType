using System.Globalization;
using System.Text;
using System.Text.Json;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Deterministic JSON serializer/deserializer for <see cref="RecoverySnapshotMetadata"/> (<c>.recovery.json</c>).
/// </summary>
public static class RecoveryMetadataJsonCodec
{
    public static string Serialize(RecoverySnapshotMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            WriteMetadata(writer, metadata);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public static Result<RecoverySnapshotMetadata, Diagnostic> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryInvalidMetadata,
                "Recovery metadata JSON cannot be empty.");
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            return ParseMetadata(doc.RootElement);
        }
        catch (JsonException ex)
        {
            return Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Invalid recovery metadata JSON: {ex.Message}");
        }
    }

    private static void WriteMetadata(Utf8JsonWriter w, RecoverySnapshotMetadata metadata)
    {
        w.WriteStartObject();
        w.WriteString("schemaVersion", metadata.SchemaVersion);
        w.WriteString("recoveryId", metadata.RecoveryId);
        w.WriteString("sessionId", metadata.SessionId);
        w.WriteString("documentId", metadata.DocumentId.Value);
        w.WriteString("documentTitle", metadata.DocumentTitle);
        w.WriteNumber("documentRevision", metadata.DocumentRevision.Value);
        w.WriteNumber("baseSavedRevision", metadata.BaseSavedRevision.Value);

        if (metadata.OriginalFilePath is not null)
        {
            w.WriteString("originalFilePath", metadata.OriginalFilePath);
        }
        else
        {
            w.WriteNull("originalFilePath");
        }

        if (metadata.OriginalFileLastWriteUtc is { } origMtime)
        {
            w.WriteString("originalFileLastWriteUtc", origMtime.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        }
        else
        {
            w.WriteNull("originalFileLastWriteUtc");
        }

        if (metadata.OriginalManifestSavedUtc is { } origSaved)
        {
            w.WriteString("originalManifestSavedUtc", origSaved.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        }
        else
        {
            w.WriteNull("originalManifestSavedUtc");
        }

        w.WriteString("autosavedUtc", metadata.AutosavedUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        w.WriteString("packageFileName", metadata.PackageFileName);
        w.WriteEndObject();
    }

    private static Result<RecoverySnapshotMetadata, Diagnostic> ParseMetadata(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryInvalidMetadata,
                "Recovery metadata root must be a JSON object.");
        }

        if (!TryReadRequiredString(root, "schemaVersion", out var schemaVersion, out var error))
        {
            return Result.Fail<RecoverySnapshotMetadata>(error!);
        }

        var versionClass = ContractVersions.ClassifyRecoveryMetadataVersion(schemaVersion);
        if (versionClass == SchemaVersionClassification.Invalid)
        {
            return Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Recovery metadata schemaVersion '{schemaVersion}' is invalid.");
        }

        if (versionClass != SchemaVersionClassification.Supported)
        {
            return Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryUnsupportedVersion,
                $"Recovery metadata schemaVersion '{schemaVersion}' is not supported.");
        }

        if (!TryReadRequiredString(root, "recoveryId", out var recoveryId, out error) ||
            !TryReadRequiredString(root, "sessionId", out var sessionId, out error) ||
            !TryReadRequiredString(root, "documentId", out var documentIdRaw, out error) ||
            !TryReadRequiredString(root, "packageFileName", out var packageFileName, out error))
        {
            return Result.Fail<RecoverySnapshotMetadata>(error!);
        }

        if (!RecoverySnapshotMetadata.TryValidateSafeSegment(recoveryId))
        {
            return Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Recovery metadata recoveryId '{recoveryId}' is not a safe identifier.");
        }

        if (!RecoverySnapshotMetadata.TryValidateSafeSegment(packageFileName) ||
            !packageFileName.EndsWith(ProjectPackagePath.FileExtension, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Recovery metadata packageFileName '{packageFileName}' is not a valid package file name.");
        }

        if (!TryReadNonNegativeRevision(root, "documentRevision", out var documentRevision, out error) ||
            !TryReadNonNegativeRevision(root, "baseSavedRevision", out var baseSavedRevision, out error))
        {
            return Result.Fail<RecoverySnapshotMetadata>(error!);
        }

        if (!TryReadRequiredDateTimeOffset(root, "autosavedUtc", out var autosavedUtc, out error))
        {
            return Result.Fail<RecoverySnapshotMetadata>(error!);
        }

        var documentTitle = TryReadOptionalString(root, "documentTitle", out var titleVal, out error)
            ? titleVal ?? string.Empty
            : string.Empty;
        if (error is not null)
        {
            return Result.Fail<RecoverySnapshotMetadata>(error);
        }

        if (!TryReadOptionalString(root, "originalFilePath", out var originalFilePath, out error))
        {
            return Result.Fail<RecoverySnapshotMetadata>(error!);
        }

        if (!TryReadOptionalDateTimeOffset(root, "originalFileLastWriteUtc", out var originalFileLastWriteUtc, out error) ||
            !TryReadOptionalDateTimeOffset(root, "originalManifestSavedUtc", out var originalManifestSavedUtc, out error))
        {
            return Result.Fail<RecoverySnapshotMetadata>(error!);
        }

        return Result.Ok(new RecoverySnapshotMetadata(
            schemaVersion,
            recoveryId,
            sessionId,
            new DocumentId(documentIdRaw),
            documentTitle,
            documentRevision,
            baseSavedRevision,
            originalFilePath,
            originalFileLastWriteUtc,
            originalManifestSavedUtc,
            autosavedUtc,
            packageFileName));
    }

    private static bool TryReadRequiredString(
        JsonElement obj,
        string propertyName,
        out string value,
        out Diagnostic? error)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) ||
            prop.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(prop.GetString()))
        {
            value = string.Empty;
            error = Diagnostic.Error(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Recovery metadata field '{propertyName}' is required and must be a non-empty string.");
            return false;
        }

        value = prop.GetString()!.Trim();
        error = null;
        return true;
    }

    private static bool TryReadOptionalString(
        JsonElement obj,
        string propertyName,
        out string? value,
        out Diagnostic? error)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            value = null;
            error = null;
            return true;
        }

        if (prop.ValueKind != JsonValueKind.String)
        {
            value = null;
            error = Diagnostic.Error(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Recovery metadata field '{propertyName}' must be a string or null.");
            return false;
        }

        var str = prop.GetString();
        value = string.IsNullOrWhiteSpace(str) ? null : str.Trim();
        error = null;
        return true;
    }

    private static bool TryReadNonNegativeRevision(
        JsonElement obj,
        string propertyName,
        out DocumentRevision revision,
        out Diagnostic? error)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) ||
            prop.ValueKind != JsonValueKind.Number ||
            !prop.TryGetInt64(out var raw) ||
            raw < 0)
        {
            revision = default;
            error = Diagnostic.Error(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Recovery metadata field '{propertyName}' must be a non-negative integer.");
            return false;
        }

        revision = new DocumentRevision(raw);
        error = null;
        return true;
    }

    private static bool TryReadRequiredDateTimeOffset(
        JsonElement obj,
        string propertyName,
        out DateTimeOffset value,
        out Diagnostic? error)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) ||
            prop.ValueKind != JsonValueKind.String ||
            !DateTimeOffset.TryParse(
                prop.GetString(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var parsed))
        {
            value = default;
            error = Diagnostic.Error(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Recovery metadata field '{propertyName}' must be a valid ISO-8601 timestamp.");
            return false;
        }

        value = parsed.ToUniversalTime();
        error = null;
        return true;
    }

    private static bool TryReadOptionalDateTimeOffset(
        JsonElement obj,
        string propertyName,
        out DateTimeOffset? value,
        out Diagnostic? error)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            value = null;
            error = null;
            return true;
        }

        if (prop.ValueKind != JsonValueKind.String ||
            !DateTimeOffset.TryParse(
                prop.GetString(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var parsed))
        {
            value = null;
            error = Diagnostic.Error(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Recovery metadata field '{propertyName}' must be a valid ISO-8601 timestamp or null.");
            return false;
        }

        value = parsed.ToUniversalTime();
        error = null;
        return true;
    }
}
