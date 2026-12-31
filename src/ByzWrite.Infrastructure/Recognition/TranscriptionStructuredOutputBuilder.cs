using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;

namespace ByzWrite.Infrastructure.Recognition;

/// <summary>
/// Builds versioned Byzantine notation transcription prompts and inlined JSON schemas
/// compatible with Gemini <c>responseJsonSchema</c> and OpenAI-compatible strict <c>json_schema</c>.
/// </summary>
public static class TranscriptionStructuredOutputBuilder
{
    public static string BuildSystemInstruction(NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var sb = new StringBuilder();
        sb.AppendLine("You are a Byzantine psaltic chant notation transcription engine for ByzWrite.");
        sb.AppendLine("Return ONLY a valid JSON object matching the required TranscriptionProposal v1.0.0 schema.");
        sb.AppendLine();
        sb.AppendLine("Strict rules:");
        sb.AppendLine("1. Copy requestId, contractVersion, notationCatalogVersion, providerId, and modelId verbatim from the user message.");
        sb.AppendLine("2. Read music lines top-to-bottom (lineIndex starting at 0). Within each line, assign strictly unique non-negative orderIndex values left-to-right shared across clusters and martyrias.");
        sb.AppendLine("3. NEVER invent SignIds. Use ONLY SignIds listed in the catalog below. Place unreadable or uncertain marks in unknowns[] with a reason and pixel bounds.");
        sb.AppendLine("4. martyria.* signs belong ONLY in line.martyrias[] (noteSignId = MartyriaBase, optional modeSignId = MartyriaComponent). NEVER put martyria.* in cluster.baseSignId.");
        sb.AppendLine("5. Ison changes belong on cluster.isonChange (kind='Set' requires pitch and optional non-stop ison.* signId; kind='Stop' forbids pitch and only allows signId='ison.stop').");
        sb.AppendLine("6. Preserve Romanian diacritics (ă â î ș ț Ă Â Î Ș Ț) and Greek monotonic/polytonic accents, breathings, and iota subscripts verbatim. Never strip accents or lowercase. Use null for absent lyrics (never whitespace).");
        sb.AppendLine("7. All bounding boxes use top-left pixel origin: x >= 0, y >= 0, width > 0, height > 0.");
        sb.AppendLine("8. Set hasLeadingContext=false if the crop starts mid-chant without an opening martyria or clear pitch/ison context.");
        sb.AppendLine();
        sb.AppendLine("Catalog SignIds by role/category:");

        AppendGroup(sb, "Cluster bases (IntervalBase / Rest / etc., canBeClusterBase=true)",
            catalog.Signs.Where(static s => s.Compatibility.CanBeClusterBase && s.SemanticRole != SemanticRole.MartyriaBase));
        AppendGroup(sb, "Attached components (fthoras, temporal, quality, accidentals, canBeComponent=true)",
            catalog.Signs.Where(static s => s.Compatibility.CanBeComponent && s.Category != SignCategory.Martyria && s.Category != SignCategory.IsonIndicator));
        AppendGroup(sb, "MartyriaBase (line.martyrias[].noteSignId)",
            catalog.Signs.Where(static s => s.Category == SignCategory.Martyria && s.SemanticRole == SemanticRole.MartyriaBase));
        AppendGroup(sb, "MartyriaComponent (line.martyrias[].modeSignId)",
            catalog.Signs.Where(static s => s.Category == SignCategory.Martyria && s.SemanticRole == SemanticRole.MartyriaComponent));
        AppendGroup(sb, "IsonIndicator (cluster.isonChange.signId)",
            catalog.Signs.Where(static s => s.Category == SignCategory.IsonIndicator));

        sb.AppendLine();
        sb.AppendLine("Valid enums:");
        sb.AppendLine("- semanticRole: BaseNeume, AttachedComponent, MartyriaBase, MartyriaComponent, IsonIndicator, StandaloneMark");
        sb.AppendLine("- anchorRole: Above, Below, Right, Left, Center, TopRight, BottomRight, Ison, Lyrics");
        sb.AppendLine("- musicalRole: SectionOpening, Verification, ScaleReset, Cadence");
        sb.AppendLine("- isonChange.kind: Set, Stop");
        sb.AppendLine("- diagnostic.severity: Info, Warning, Error");

        return sb.ToString();
    }

    public static string BuildUserPrompt(TranscriptionRequest request, string providerId, string modelId)
    {
        ArgumentNullException.ThrowIfNull(request);

        var sb = new StringBuilder();
        sb.AppendLine("Transcribe this cropped Byzantine chant passage into structured TranscriptionProposal JSON.");
        sb.AppendLine(CultureInfo.InvariantCulture, $"requestId: {request.RequestId}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"contractVersion: {request.ContractVersion}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"notationCatalogVersion: {request.NotationCatalogVersion}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"providerId: {providerId}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"modelId: {modelId}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"languages: {string.Join(", ", request.Languages)}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"cropSizePx: {request.Region.Width:F0}x{request.Region.Height:F0}");
        if (request.Hints is { } hints)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"hints: expectPolytonicGreek={hints.ExpectPolytonicGreek}, detectIson={hints.DetectIson}, detectMartyria={hints.DetectMartyria}");
        }

        return sb.ToString();
    }

    /// <summary>
    /// Builds a flat, inlined JSON Schema without <c>$defs</c>, <c>$ref</c>, <c>oneOf</c>, or giant SignId enums
    /// so structured decoding succeeds within provider state limits.
    /// </summary>
    public static JsonObject BuildProposalResponseJsonSchema()
    {
        var bboxSchema = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("x", "y", "width", "height"),
            ["properties"] = new JsonObject
            {
                ["x"] = new JsonObject { ["type"] = "number", ["minimum"] = 0 },
                ["y"] = new JsonObject { ["type"] = "number", ["minimum"] = 0 },
                ["width"] = new JsonObject { ["type"] = "number", ["minimum"] = 0.01 },
                ["height"] = new JsonObject { ["type"] = "number", ["minimum"] = 0.01 },
            },
        };

        var nullableBboxSchema = new JsonObject
        {
            ["type"] = new JsonArray("object", "null"),
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("x", "y", "width", "height"),
            ["properties"] = new JsonObject
            {
                ["x"] = new JsonObject { ["type"] = "number", ["minimum"] = 0 },
                ["y"] = new JsonObject { ["type"] = "number", ["minimum"] = 0 },
                ["width"] = new JsonObject { ["type"] = "number", ["minimum"] = 0.01 },
                ["height"] = new JsonObject { ["type"] = "number", ["minimum"] = 0.01 },
            },
        };

        var pitchSchema = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("stepName", "octaveOffset"),
            ["properties"] = new JsonObject
            {
                ["stepName"] = new JsonObject { ["type"] = "string" },
                ["octaveOffset"] = new JsonObject { ["type"] = "integer" },
            },
        };

        var nullablePitchSchema = new JsonObject
        {
            ["type"] = new JsonArray("object", "null"),
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("stepName", "octaveOffset"),
            ["properties"] = new JsonObject
            {
                ["stepName"] = new JsonObject { ["type"] = "string" },
                ["octaveOffset"] = new JsonObject { ["type"] = "integer" },
            },
        };

        var nullableIsonSchema = new JsonObject
        {
            ["type"] = new JsonArray("object", "null"),
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("kind", "pitch", "signId"),
            ["properties"] = new JsonObject
            {
                ["kind"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray("Set", "Stop") },
                ["pitch"] = nullablePitchSchema,
                ["signId"] = new JsonObject { ["type"] = new JsonArray("string", "null") },
            },
        };

        var componentSchema = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("signId", "semanticRole", "anchorRole", "bounds"),
            ["properties"] = new JsonObject
            {
                ["signId"] = new JsonObject { ["type"] = "string" },
                ["semanticRole"] = new JsonObject
                {
                    ["type"] = "string",
                    ["enum"] = new JsonArray("BaseNeume", "AttachedComponent", "MartyriaBase", "MartyriaComponent", "IsonIndicator", "StandaloneMark"),
                },
                ["anchorRole"] = new JsonObject
                {
                    ["type"] = "string",
                    ["enum"] = new JsonArray("Above", "Below", "Right", "Left", "Center", "TopRight", "BottomRight", "Ison", "Lyrics"),
                },
                ["bounds"] = nullableBboxSchema.DeepClone(),
            },
        };

        var clusterSchema = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("orderIndex", "baseSignId", "components", "lyrics", "isonChange", "bounds", "confidence"),
            ["properties"] = new JsonObject
            {
                ["orderIndex"] = new JsonObject { ["type"] = "integer", ["minimum"] = 0 },
                ["baseSignId"] = new JsonObject { ["type"] = "string" },
                ["components"] = new JsonObject { ["type"] = "array", ["items"] = componentSchema },
                ["lyrics"] = new JsonObject { ["type"] = new JsonArray("string", "null") },
                ["isonChange"] = nullableIsonSchema,
                ["bounds"] = nullableBboxSchema.DeepClone(),
                ["confidence"] = new JsonObject { ["type"] = new JsonArray("number", "null"), ["minimum"] = 0, ["maximum"] = 1 },
            },
        };

        var martyriaSchema = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("orderIndex", "noteSignId", "modeSignId", "targetPitch", "musicalRole", "bounds"),
            ["properties"] = new JsonObject
            {
                ["orderIndex"] = new JsonObject { ["type"] = "integer", ["minimum"] = 0 },
                ["noteSignId"] = new JsonObject { ["type"] = "string" },
                ["modeSignId"] = new JsonObject { ["type"] = new JsonArray("string", "null") },
                ["targetPitch"] = pitchSchema,
                ["musicalRole"] = new JsonObject
                {
                    ["type"] = "string",
                    ["enum"] = new JsonArray("SectionOpening", "Verification", "ScaleReset", "Cadence"),
                },
                ["bounds"] = nullableBboxSchema.DeepClone(),
            },
        };

        var lineSchema = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("lineIndex", "clusters", "martyrias"),
            ["properties"] = new JsonObject
            {
                ["lineIndex"] = new JsonObject { ["type"] = "integer", ["minimum"] = 0 },
                ["clusters"] = new JsonObject { ["type"] = "array", ["items"] = clusterSchema },
                ["martyrias"] = new JsonObject { ["type"] = "array", ["items"] = martyriaSchema },
            },
        };

        var unknownSchema = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("reason", "bounds", "candidateText"),
            ["properties"] = new JsonObject
            {
                ["reason"] = new JsonObject { ["type"] = "string" },
                ["bounds"] = bboxSchema,
                ["candidateText"] = new JsonObject { ["type"] = new JsonArray("string", "null") },
            },
        };

        var diagnosticSchema = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("code", "message", "severity", "sourceId"),
            ["properties"] = new JsonObject
            {
                ["code"] = new JsonObject { ["type"] = "string" },
                ["message"] = new JsonObject { ["type"] = "string" },
                ["severity"] = new JsonObject
                {
                    ["type"] = "string",
                    ["enum"] = new JsonArray("Info", "Warning", "Error"),
                },
                ["sourceId"] = new JsonObject { ["type"] = new JsonArray("string", "null") },
            },
        };

        return new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray(
                "requestId",
                "contractVersion",
                "notationCatalogVersion",
                "providerId",
                "modelId",
                "hasLeadingContext",
                "lines",
                "unknowns",
                "diagnostics",
                "confidence"),
            ["properties"] = new JsonObject
            {
                ["requestId"] = new JsonObject { ["type"] = "string" },
                ["contractVersion"] = new JsonObject { ["type"] = "string" },
                ["notationCatalogVersion"] = new JsonObject { ["type"] = "string" },
                ["providerId"] = new JsonObject { ["type"] = "string" },
                ["modelId"] = new JsonObject { ["type"] = "string" },
                ["hasLeadingContext"] = new JsonObject { ["type"] = "boolean" },
                ["lines"] = new JsonObject { ["type"] = "array", ["items"] = lineSchema },
                ["unknowns"] = new JsonObject { ["type"] = "array", ["items"] = unknownSchema },
                ["diagnostics"] = new JsonObject { ["type"] = "array", ["items"] = diagnosticSchema },
                ["confidence"] = new JsonObject { ["type"] = new JsonArray("number", "null"), ["minimum"] = 0, ["maximum"] = 1 },
            },
        };
    }

    private static void AppendGroup(StringBuilder sb, string label, IEnumerable<CatalogSignEntry> entries)
    {
        var ids = entries
            .Select(static e => e.SignId.Value)
            .OrderBy(static id => id, StringComparer.Ordinal)
            .ToList();
        if (ids.Count == 0)
        {
            return;
        }

        sb.AppendLine(CultureInfo.InvariantCulture, $"- {label}: {string.Join(", ", ids)}");
    }
}
