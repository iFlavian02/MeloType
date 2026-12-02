using System.Collections.Immutable;
using System.Text.Json;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Catalog;

public static class NotationCatalogLoader
{
    public static Result<NotationCatalog, ImmutableArray<Diagnostic>> LoadFromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<NotationCatalog>([
                Diagnostic.Error(DiagnosticCodes.CatInvalidJson, "Catalog JSON cannot be empty."),
            ]);
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return ParseCatalog(document.RootElement);
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<NotationCatalog>([
                Diagnostic.Error(DiagnosticCodes.CatInvalidJson, $"Invalid catalog JSON: {ex.Message}"),
            ]);
        }
    }

    public static Result<NotationCatalog, ImmutableArray<Diagnostic>> LoadFromStream(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        try
        {
            using var document = JsonDocument.Parse(stream);
            return ParseCatalog(document.RootElement);
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<NotationCatalog>([
                Diagnostic.Error(DiagnosticCodes.CatInvalidJson, $"Invalid catalog JSON: {ex.Message}"),
            ]);
        }
    }

    private static Result<NotationCatalog, ImmutableArray<Diagnostic>> ParseCatalog(JsonElement root)
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (root.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CatInvalidJson, "Catalog root must be a JSON object."));
            return Result.FailMulti<NotationCatalog>(diagnostics.ToImmutable());
        }

        var schemaVersion = ReadRequiredString(root, "schemaVersion", diagnostics);
        var catalogVersion = ReadRequiredString(root, "catalogVersion", diagnostics);
        var catalogId = ReadRequiredString(root, "catalogId", diagnostics);
        var displayName = ReadRequiredString(root, "displayName", diagnostics);
        var description = ReadRequiredString(root, "description", diagnostics);

        if (schemaVersion is not null && !IsSupportedMajorVersion(schemaVersion, 1))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatUnsupportedSchemaVersion,
                $"Unsupported catalog schemaVersion '{schemaVersion}'. Expected 1.x.y."));
        }

        var signs = ImmutableArray.CreateBuilder<CatalogSignEntry>();
        var seenSignIds = new HashSet<SignId>();

        if (!root.TryGetProperty("signs", out var signsElement) || signsElement.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CatMissingRequiredField, "Missing required array 'signs'."));
        }
        else if (signsElement.GetArrayLength() == 0)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CatEmptySigns, "Catalog 'signs' array cannot be empty."));
        }
        else
        {
            foreach (var signElement in signsElement.EnumerateArray())
            {
                var entry = ParseSignEntry(signElement, diagnostics);
                if (entry is not null)
                {
                    if (!seenSignIds.Add(entry.SignId))
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.CatDuplicateSignId,
                            $"Duplicate signId '{entry.SignId.Value}' in catalog.",
                            entry.SignId.Value));
                    }
                    else
                    {
                        signs.Add(entry);
                    }
                }
            }
        }

        var issues = ImmutableArray.CreateBuilder<CatalogIssue>();
        if (!root.TryGetProperty("openIssues", out var issuesElement) || issuesElement.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CatMissingRequiredField, "Missing required array 'openIssues'."));
        }
        else
        {
            foreach (var issueElement in issuesElement.EnumerateArray())
            {
                var issue = ParseIssue(issueElement, diagnostics);
                if (issue is not null)
                {
                    issues.Add(issue);
                }
            }
        }

        if (diagnostics.Count > 0)
        {
            return Result.FailMulti<NotationCatalog>(diagnostics.ToImmutable());
        }

        return Result.OkMulti(new NotationCatalog(
            schemaVersion!,
            catalogVersion!,
            catalogId!,
            displayName!,
            description!,
            signs.ToImmutable(),
            issues.ToImmutable()));
    }

    private static CatalogSignEntry? ParseSignEntry(JsonElement element, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CatInvalidJson, "Sign entry must be a JSON object."));
            return null;
        }

        var signIdText = ReadRequiredString(element, "signId", diagnostics);
        var tier = ReadRequiredEnum<CatalogTier>(element, "tier", diagnostics, signIdText);
        var category = ReadRequiredEnum<SignCategory>(element, "category", diagnostics, signIdText);
        var semanticRole = ReadRequiredEnum<SemanticRole>(element, "semanticRole", diagnostics, signIdText);
        var nameEn = ReadRequiredString(element, "nameEn", diagnostics, signIdText);
        var nameRo = ReadRequiredString(element, "nameRo", diagnostics, signIdText);
        var nameEl = ReadRequiredString(element, "nameEl", diagnostics, signIdText);
        var visualExample = ReadRequiredString(element, "visualExample", diagnostics, signIdText);
        var allowedAnchorRoles = ReadRequiredAnchorRoles(element, "allowedAnchorRoles", diagnostics, signIdText);
        var compatibility = ParseCompatibility(element, diagnostics, signIdText);
        var status = ParseSupportStatus(element, diagnostics, signIdText);
        var openIssueIds = ReadRequiredStringArray(element, "openIssueIds", diagnostics, signIdText);

        var playbackHint = element.TryGetProperty("minimalPlaybackHint", out var hintElem) && hintElem.ValueKind == JsonValueKind.Object
            ? ParsePlaybackHint(hintElem)
            : null;
        var shortcutHint = element.TryGetProperty("defaultShortcut", out var shortcutElem) && shortcutElem.ValueKind == JsonValueKind.Object
            ? ParseShortcutHint(shortcutElem, diagnostics, signIdText)
            : null;
        var ezRef = element.TryGetProperty("ezReference", out var ezElem) && ezElem.ValueKind == JsonValueKind.Object
            ? ParseEzReference(ezElem, diagnostics, signIdText)
            : null;
        var notes = element.TryGetProperty("notes", out var notesElem) && notesElem.ValueKind == JsonValueKind.String
            ? notesElem.GetString()
            : null;

        if (signIdText is null || tier is null || category is null || semanticRole is null ||
            nameEn is null || nameRo is null || nameEl is null || visualExample is null ||
            allowedAnchorRoles is null || compatibility is null || status is null || openIssueIds is null)
        {
            return null;
        }

        return new CatalogSignEntry(
            new SignId(signIdText),
            tier.Value,
            category.Value,
            semanticRole.Value,
            nameEn,
            nameRo,
            nameEl,
            visualExample,
            allowedAnchorRoles.Value,
            compatibility,
            status,
            openIssueIds.Value,
            playbackHint,
            shortcutHint,
            ezRef,
            notes);
    }

    private static CompatibilityRules? ParseCompatibility(
        JsonElement parent,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId)
    {
        if (!parent.TryGetProperty("compatibility", out var compElem) || compElem.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatMissingRequiredField,
                "Missing required object 'compatibility'.",
                sourceId));
            return null;
        }

        var canBeBase = ReadRequiredBool(compElem, "canBeClusterBase", diagnostics, sourceId);
        var canBeComponent = ReadRequiredBool(compElem, "canBeComponent", diagnostics, sourceId);
        var maxPerCluster = ReadRequiredInt(compElem, "maxPerCluster", diagnostics, sourceId);
        var mutuallyExclusive = ReadRequiredStringArray(compElem, "mutuallyExclusiveWith", diagnostics, sourceId);

        var requiredBase = ImmutableArray.CreateBuilder<SignCategory>();
        if (compElem.TryGetProperty("requiredBaseCategories", out var reqElem))
        {
            if (reqElem.ValueKind != JsonValueKind.Array)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatInvalidJson,
                    "'requiredBaseCategories' must be an array.",
                    sourceId));
            }
            else
            {
                foreach (var item in reqElem.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String &&
                        Enum.TryParse<SignCategory>(item.GetString(), ignoreCase: true, out var cat))
                    {
                        requiredBase.Add(cat);
                    }
                    else
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.CatInvalidEnum,
                            $"Invalid SignCategory '{item}' in requiredBaseCategories.",
                            sourceId));
                    }
                }
            }
        }

        if (canBeBase is null || canBeComponent is null || maxPerCluster is null || mutuallyExclusive is null)
        {
            return null;
        }

        return new CompatibilityRules(
            canBeBase.Value,
            canBeComponent.Value,
            maxPerCluster.Value,
            [.. mutuallyExclusive.Value.Select(static s => new SignId(s))],
            requiredBase.ToImmutable());
    }

    private static SupportStatus? ParseSupportStatus(
        JsonElement parent,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId)
    {
        if (!parent.TryGetProperty("status", out var statusElem) || statusElem.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatMissingRequiredField,
                "Missing required object 'status'.",
                sourceId));
            return null;
        }

        var editing = ReadRequiredEnum<EditingSupportStatus>(statusElem, "editing", diagnostics, sourceId);
        var display = ReadRequiredEnum<DisplaySupportStatus>(statusElem, "display", diagnostics, sourceId);
        var playback = ReadRequiredEnum<PlaybackSupportStatus>(statusElem, "playback", diagnostics, sourceId);
        var ai = ReadRequiredEnum<AiSupportStatus>(statusElem, "ai", diagnostics, sourceId);

        if (editing is null || display is null || playback is null || ai is null)
        {
            return null;
        }

        return new SupportStatus(editing.Value, display.Value, playback.Value, ai.Value);
    }

    private static MinimalPlaybackHint ParsePlaybackHint(JsonElement elem)
    {
        int? stepDelta = elem.TryGetProperty("stepDelta", out var sd) && sd.ValueKind == JsonValueKind.Number
            ? sd.GetInt32()
            : null;
        var stepSeq = ImmutableArray<int>.Empty;
        if (elem.TryGetProperty("stepSequence", out var seq) && seq.ValueKind == JsonValueKind.Array)
        {
            stepSeq = [.. seq.EnumerateArray().Where(static x => x.ValueKind == JsonValueKind.Number).Select(static x => x.GetInt32())];
        }

        double? beatsDelta = elem.TryGetProperty("beatsDelta", out var bd) && bd.ValueKind == JsonValueKind.Number
            ? bd.GetDouble()
            : null;
        int? durationDivisor = elem.TryGetProperty("durationDivisor", out var dd) && dd.ValueKind == JsonValueKind.Number
            ? dd.GetInt32()
            : null;
        var isonPitch = elem.TryGetProperty("isonPitch", out var ip) && ip.ValueKind == JsonValueKind.String
            ? ip.GetString()
            : null;
        var notes = elem.TryGetProperty("notes", out var n) && n.ValueKind == JsonValueKind.String
            ? n.GetString()
            : null;

        return new MinimalPlaybackHint(stepDelta, stepSeq, beatsDelta, durationDivisor, isonPitch, notes);
    }

    private static ShortcutHint? ParseShortcutHint(
        JsonElement elem,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId)
    {
        var mode = ReadRequiredString(elem, "mode", diagnostics, sourceId);
        var physicalKey = ReadRequiredString(elem, "physicalKey", diagnostics, sourceId);
        var modifiers = ReadRequiredStringArray(elem, "modifiers", diagnostics, sourceId);
        var provisional = ReadRequiredBool(elem, "provisional", diagnostics, sourceId);

        if (mode is null || physicalKey is null || modifiers is null || provisional is null)
        {
            return null;
        }

        return new ShortcutHint(mode, physicalKey, modifiers.Value, provisional.Value);
    }

    private static EzReference? ParseEzReference(
        JsonElement elem,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId)
    {
        var subFontId = ReadRequiredString(elem, "subFontId", diagnostics, sourceId);
        var character = ReadRequiredString(elem, "char", diagnostics, sourceId);
        var charCode = ReadRequiredInt(elem, "charCode", diagnostics, sourceId);
        var verified = ReadRequiredBool(elem, "verifiedInProbe", diagnostics, sourceId);

        var contextual = ImmutableArray<string>.Empty;
        if (elem.TryGetProperty("contextualChars", out var ctx) && ctx.ValueKind == JsonValueKind.Array)
        {
            contextual = [.. ctx.EnumerateArray().Where(static x => x.ValueKind == JsonValueKind.String).Select(static x => x.GetString()!)];
        }

        if (subFontId is null || character is null || charCode is null || verified is null)
        {
            return null;
        }

        return new EzReference(subFontId, character, charCode.Value, contextual, verified.Value);
    }

    private static CatalogIssue? ParseIssue(JsonElement elem, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (elem.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CatInvalidJson, "Issue entry must be a JSON object."));
            return null;
        }

        var issueId = ReadRequiredString(elem, "issueId", diagnostics);
        var title = ReadRequiredString(elem, "title", diagnostics, issueId);
        var severity = ReadRequiredEnum<IssueSeverity>(elem, "severity", diagnostics, issueId);
        var owner = ReadRequiredEnum<IssueOwner>(elem, "owner", diagnostics, issueId);
        var affected = ReadRequiredStringArray(elem, "affectedSignIds", diagnostics, issueId);
        var description = ReadRequiredString(elem, "description", diagnostics, issueId);
        var resolution = ReadRequiredString(elem, "resolutionCriteria", diagnostics, issueId);
        var status = ReadRequiredEnum<IssueStatus>(elem, "status", diagnostics, issueId);

        if (issueId is null || title is null || severity is null || owner is null ||
            affected is null || description is null || resolution is null || status is null)
        {
            return null;
        }

        return new CatalogIssue(
            issueId,
            title,
            severity.Value,
            owner.Value,
            affected.Value,
            description,
            resolution,
            status.Value);
    }

    private static string? ReadRequiredString(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatMissingRequiredField,
                $"Missing or non-string required field '{propertyName}'.",
                sourceId));
            return null;
        }

        var value = prop.GetString();
        if (string.IsNullOrWhiteSpace(value))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatMissingRequiredField,
                $"Required field '{propertyName}' cannot be empty.",
                sourceId));
            return null;
        }

        return value;
    }

    private static bool? ReadRequiredBool(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) ||
            (prop.ValueKind != JsonValueKind.True && prop.ValueKind != JsonValueKind.False))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatMissingRequiredField,
                $"Missing or non-boolean required field '{propertyName}'.",
                sourceId));
            return null;
        }

        return prop.GetBoolean();
    }

    private static int? ReadRequiredInt(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) ||
            prop.ValueKind != JsonValueKind.Number ||
            !prop.TryGetInt32(out var value))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatMissingRequiredField,
                $"Missing or non-integer required field '{propertyName}'.",
                sourceId));
            return null;
        }

        return value;
    }

    private static TEnum? ReadRequiredEnum<TEnum>(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
        where TEnum : struct, Enum
    {
        var text = ReadRequiredString(obj, propertyName, diagnostics, sourceId);
        if (text is null)
        {
            return null;
        }

        if (!Enum.TryParse<TEnum>(text, ignoreCase: true, out var parsed))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatInvalidEnum,
                $"Invalid {typeof(TEnum).Name} value '{text}' for '{propertyName}'.",
                sourceId));
            return null;
        }

        return parsed;
    }

    private static ImmutableArray<string>? ReadRequiredStringArray(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatMissingRequiredField,
                $"Missing required array '{propertyName}'.",
                sourceId));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<string>();
        foreach (var item in prop.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString()))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatInvalidJson,
                    $"Array '{propertyName}' must contain non-empty strings.",
                    sourceId));
                return null;
            }

            builder.Add(item.GetString()!);
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<AnchorRole>? ReadRequiredAnchorRoles(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        var strings = ReadRequiredStringArray(obj, propertyName, diagnostics, sourceId);
        if (strings is null)
        {
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<AnchorRole>();
        foreach (var value in strings.Value)
        {
            if (!Enum.TryParse<AnchorRole>(value, ignoreCase: true, out var role))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatInvalidEnum,
                    $"Invalid AnchorRole '{value}' in '{propertyName}'.",
                    sourceId));
                return null;
            }

            builder.Add(role);
        }

        return builder.ToImmutable();
    }

    private static bool IsSupportedMajorVersion(string version, int expectedMajor)
    {
        var parts = version.Split('.');
        return parts.Length == 3 && int.TryParse(parts[0], out var major) && major == expectedMajor;
    }
}
