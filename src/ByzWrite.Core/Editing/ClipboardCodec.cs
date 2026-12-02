using System.Text.Json;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Editing;

public static class ClipboardCodec
{
    public static string Serialize(ClipboardFragment fragment)
    {
        ArgumentNullException.ThrowIfNull(fragment);

        var styles = new DocumentStyles(
            fragment.ReferencedParagraphStyles,
            fragment.ReferencedTextStyles,
            fragment.ReferencedMusicStyles,
            fragment.ReferencedParagraphStyles.Length > 0 ? fragment.ReferencedParagraphStyles[0].Id : DocumentStyles.BuiltinParagraphStyleId,
            fragment.ReferencedTextStyles.Length > 0 ? fragment.ReferencedTextStyles[0].Id : DocumentStyles.BuiltinTextStyleId,
            fragment.ReferencedMusicStyles.Length > 0 ? fragment.ReferencedMusicStyles[0].Id : DocumentStyles.BuiltinMusicStyleId);

        var wrapperDoc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_clipboard_fragment"),
            DocumentMetadata.Empty,
            PageSettings.DefaultA4,
            styles,
            fragment.SourceMusicSections,
            fragment.Blocks,
            fragment.ReferencedAssets);

        var docJson = BookDocumentJsonCodec.Serialize(wrapperDoc);

        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("formatVersion", fragment.FormatVersion);
            w.WriteString("plainTextFallback", fragment.PlainTextFallback);
            w.WritePropertyName("payload");
            using var docElement = JsonDocument.Parse(docJson);
            docElement.RootElement.WriteTo(w);
            w.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    public static Result<ClipboardFragment, Diagnostic> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.Fail<ClipboardFragment>(DiagnosticCodes.ClipInvalidFormat, "Clipboard JSON cannot be empty.");
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Result.Fail<ClipboardFragment>(DiagnosticCodes.ClipInvalidFormat, "Clipboard root must be a JSON object.");
            }

            if (!root.TryGetProperty("formatVersion", out var verEl) || verEl.ValueKind != JsonValueKind.String)
            {
                return Result.Fail<ClipboardFragment>(DiagnosticCodes.ClipInvalidFormat, "Clipboard missing 'formatVersion'.");
            }

            var version = verEl.GetString();
            if (!ContractVersions.IsMajorSupported(version, 1))
            {
                return Result.Fail<ClipboardFragment>(
                    DiagnosticCodes.ClipUnsupportedVersion,
                    $"Unsupported clipboard formatVersion '{version}'.");
            }

            if (!root.TryGetProperty("payload", out var payloadEl) || payloadEl.ValueKind != JsonValueKind.Object)
            {
                return Result.Fail<ClipboardFragment>(DiagnosticCodes.ClipInvalidFormat, "Clipboard missing 'payload' object.");
            }

            var parsedDoc = BookDocumentJsonCodec.Deserialize(payloadEl.GetRawText());
            if (parsedDoc.IsFailure)
            {
                return Result.Fail<ClipboardFragment>(parsedDoc.Error[0]);
            }

            var plainText = root.TryGetProperty("plainTextFallback", out var ptEl) && ptEl.ValueKind == JsonValueKind.String
                ? ptEl.GetString() ?? string.Empty
                : string.Empty;

            var d = parsedDoc.Value;
            return Result.Ok(new ClipboardFragment(
                version!,
                d.Blocks,
                d.Styles.ParagraphStyles,
                d.Styles.TextStyles,
                d.Styles.MusicStyles,
                d.Assets,
                d.MusicSections,
                plainText));
        }
        catch (JsonException ex)
        {
            return Result.Fail<ClipboardFragment>(DiagnosticCodes.ClipInvalidFormat, $"Invalid clipboard JSON: {ex.Message}");
        }
    }
}
