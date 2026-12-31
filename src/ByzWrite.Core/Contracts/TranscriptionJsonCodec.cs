using System.Collections.Immutable;
using System.Text.Json;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class TranscriptionJsonCodec
{
    public static string SerializeRequest(TranscriptionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("requestId", request.RequestId);
            w.WriteString("contractVersion", request.ContractVersion);
            w.WriteString("notationCatalogVersion", request.NotationCatalogVersion);
            w.WriteNumber("sourcePage", request.SourcePage);
            w.WritePropertyName("region");
            w.WriteStartObject();
            w.WriteNumber("x", request.Region.X);
            w.WriteNumber("y", request.Region.Y);
            w.WriteNumber("width", request.Region.Width);
            w.WriteNumber("height", request.Region.Height);
            w.WriteNumber("rotationDegrees", request.Region.RotationDegrees);
            w.WriteEndObject();
            w.WriteString("imageMediaType", request.ImageMediaType);
            w.WriteString("imageBase64", request.ImageBase64);
            w.WritePropertyName("languages");
            w.WriteStartArray();
            foreach (var lang in request.Languages)
            {
                w.WriteStringValue(lang);
            }

            w.WriteEndArray();
            if (request.Hints is not null)
            {
                w.WritePropertyName("hints");
                w.WriteStartObject();
                w.WriteBoolean("expectPolytonicGreek", request.Hints.ExpectPolytonicGreek);
                w.WriteBoolean("detectIson", request.Hints.DetectIson);
                w.WriteBoolean("detectMartyria", request.Hints.DetectMartyria);
                w.WriteEndObject();
            }
            else
            {
                w.WriteNull("hints");
            }

            w.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    public static Result<TranscriptionRequest, ImmutableArray<Diagnostic>> DeserializeRequest(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<TranscriptionRequest>([
                Diagnostic.Error(DiagnosticCodes.ContractInvalidJson, "TranscriptionRequest JSON cannot be empty."),
            ]);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
            if (root.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidJson, "TranscriptionRequest root must be a JSON object."));
                return Result.FailMulti<TranscriptionRequest>(diagnostics.ToImmutable());
            }

            var requestId = ReadRequiredString(root, "requestId", diagnostics);
            var contractVersion = ReadRequiredString(root, "contractVersion", diagnostics);
            if (contractVersion is not null && !ContractVersions.IsMajorSupported(contractVersion, 1))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.ContractUnsupportedVersion,
                    $"Unsupported TranscriptionRequest contractVersion '{contractVersion}'. Expected 1.x.y."));
            }

            var catalogVersion = ReadRequiredString(root, "notationCatalogVersion", diagnostics);
            var sourcePage = ReadRequiredInt(root, "sourcePage", diagnostics);
            var mediaType = ReadRequiredString(root, "imageMediaType", diagnostics);
            var imageBase64 = ReadRequiredString(root, "imageBase64", diagnostics);

            TranscriptionRegion? region = null;
            if (!root.TryGetProperty("region", out var regEl) || regEl.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required object 'region'."));
            }
            else
            {
                var rx = ReadRequiredDouble(regEl, "x", diagnostics);
                var ry = ReadRequiredDouble(regEl, "y", diagnostics);
                var rw = ReadRequiredDouble(regEl, "width", diagnostics);
                var rh = ReadRequiredDouble(regEl, "height", diagnostics);
                var rot = regEl.TryGetProperty("rotationDegrees", out var rotEl) && rotEl.ValueKind == JsonValueKind.Number
                    ? rotEl.GetDouble()
                    : 0.0;
                if (rx is not null && ry is not null && rw is not null && rh is not null)
                {
                    if (rw.Value <= 0 || rh.Value <= 0)
                    {
                        diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, "Region width and height must be positive."));
                    }
                    else
                    {
                        region = new TranscriptionRegion(rx.Value, ry.Value, rw.Value, rh.Value, rot);
                    }
                }
            }

            var languages = ImmutableArray.CreateBuilder<string>();
            if (!root.TryGetProperty("languages", out var langArr) || langArr.ValueKind != JsonValueKind.Array || langArr.GetArrayLength() == 0)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing or empty required array 'languages'."));
            }
            else
            {
                foreach (var l in langArr.EnumerateArray())
                {
                    if (l.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(l.GetString()))
                    {
                        languages.Add(l.GetString()!);
                    }
                    else
                    {
                        diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, "Languages array entries must be non-empty strings."));
                    }
                }
            }

            TranscriptionOptions? hints = null;
            if (root.TryGetProperty("hints", out var hEl) && hEl.ValueKind == JsonValueKind.Object)
            {
                hints = new TranscriptionOptions(
                    hEl.TryGetProperty("expectPolytonicGreek", out var epg) && epg.ValueKind == JsonValueKind.True,
                    !hEl.TryGetProperty("detectIson", out var di) || di.ValueKind != JsonValueKind.False,
                    !hEl.TryGetProperty("detectMartyria", out var dm) || dm.ValueKind != JsonValueKind.False);
            }

            if (diagnostics.Count > 0 || requestId is null || contractVersion is null || catalogVersion is null ||
                sourcePage is null || region is null || mediaType is null || imageBase64 is null)
            {
                return Result.FailMulti<TranscriptionRequest>(diagnostics.ToImmutable());
            }

            return Result.OkMulti(new TranscriptionRequest(
                requestId,
                contractVersion,
                catalogVersion,
                sourcePage.Value,
                region,
                mediaType,
                imageBase64,
                languages.ToImmutable(),
                hints));
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<TranscriptionRequest>([
                Diagnostic.Error(DiagnosticCodes.ContractInvalidJson, $"Invalid TranscriptionRequest JSON: {ex.Message}"),
            ]);
        }
    }

    public static string SerializeProposal(TranscriptionProposal proposal)
    {
        ArgumentNullException.ThrowIfNull(proposal);

        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            WriteProposalObject(w, proposal);
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    internal static void WriteProposalObject(Utf8JsonWriter w, TranscriptionProposal proposal)
    {
        w.WriteStartObject();
        w.WriteString("requestId", proposal.RequestId);
        w.WriteString("contractVersion", proposal.ContractVersion);
        w.WriteString("notationCatalogVersion", proposal.NotationCatalogVersion);
        w.WriteString("providerId", proposal.ProviderId);
        w.WriteString("modelId", proposal.ModelId);
        w.WriteBoolean("hasLeadingContext", proposal.HasLeadingContext);

        w.WritePropertyName("lines");
        w.WriteStartArray();
        foreach (var line in proposal.Lines)
        {
            w.WriteStartObject();
            w.WriteNumber("lineIndex", line.LineIndex);
            w.WritePropertyName("clusters");
            w.WriteStartArray();
            foreach (var c in line.Clusters)
            {
                w.WriteStartObject();
                w.WriteNumber("orderIndex", c.OrderIndex);
                w.WriteString("baseSignId", c.BaseSignId.Value);
                w.WritePropertyName("components");
                w.WriteStartArray();
                foreach (var comp in c.Components)
                {
                    w.WriteStartObject();
                    w.WriteString("signId", comp.SignId.Value);
                    w.WriteString("semanticRole", comp.SemanticRole.ToString());
                    w.WriteString("anchorRole", comp.AnchorRole.ToString());
                    WriteOptionalBounds(w, "bounds", comp.Bounds);
                    w.WriteEndObject();
                }

                w.WriteEndArray();
                w.WriteString("lyrics", c.Lyrics);
                if (c.IsonChange is not null)
                {
                    w.WritePropertyName("isonChange");
                    w.WriteStartObject();
                    w.WriteString("kind", c.IsonChange.Kind.ToString());
                    if (c.IsonChange.Pitch is not null)
                    {
                        w.WritePropertyName("pitch");
                        w.WriteStartObject();
                        w.WriteString("stepName", c.IsonChange.Pitch.StepName);
                        w.WriteNumber("octaveOffset", c.IsonChange.Pitch.OctaveOffset);
                        w.WriteEndObject();
                    }
                    else
                    {
                        w.WriteNull("pitch");
                    }

                    w.WriteString("signId", c.IsonChange.SignId?.Value);
                    w.WriteEndObject();
                }
                else
                {
                    w.WriteNull("isonChange");
                }

                WriteOptionalBounds(w, "bounds", c.Bounds);
                if (c.Confidence is { } conf)
                {
                    w.WriteNumber("confidence", conf);
                }
                else
                {
                    w.WriteNull("confidence");
                }

                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WritePropertyName("martyrias");
            w.WriteStartArray();
            foreach (var m in line.Martyrias)
            {
                w.WriteStartObject();
                w.WriteNumber("orderIndex", m.OrderIndex);
                w.WriteString("noteSignId", m.NoteSignId.Value);
                w.WriteString("modeSignId", m.ModeSignId?.Value);
                w.WritePropertyName("targetPitch");
                w.WriteStartObject();
                w.WriteString("stepName", m.TargetPitch.StepName);
                w.WriteNumber("octaveOffset", m.TargetPitch.OctaveOffset);
                w.WriteEndObject();
                w.WriteString("musicalRole", m.MusicalRole.ToString());
                WriteOptionalBounds(w, "bounds", m.Bounds);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteEndObject();
        }

        w.WriteEndArray();

        w.WritePropertyName("unknowns");
        w.WriteStartArray();
        foreach (var u in proposal.Unknowns)
        {
            w.WriteStartObject();
            w.WriteString("reason", u.Reason);
            WriteOptionalBounds(w, "bounds", u.Bounds);
            w.WriteString("candidateText", u.CandidateText);
            w.WriteEndObject();
        }

        w.WriteEndArray();

        w.WritePropertyName("diagnostics");
        w.WriteStartArray();
        foreach (var d in proposal.Diagnostics)
        {
            w.WriteStartObject();
            w.WriteString("code", d.Code);
            w.WriteString("message", d.Message);
            w.WriteString("severity", d.Severity.ToString());
            w.WriteString("sourceId", d.SourceId);
            w.WriteEndObject();
        }

        w.WriteEndArray();

        if (proposal.Confidence is { } pConf)
        {
            w.WriteNumber("confidence", pConf);
        }
        else
        {
            w.WriteNull("confidence");
        }

        w.WriteEndObject();
    }

    public static Result<TranscriptionProposal, ImmutableArray<Diagnostic>> DeserializeProposal(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<TranscriptionProposal>([
                Diagnostic.Error(DiagnosticCodes.ContractInvalidJson, "TranscriptionProposal JSON cannot be empty."),
            ]);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
            var proposal = ReadProposalObject(root, diagnostics);
            if (diagnostics.Count > 0 || proposal is null)
            {
                return Result.FailMulti<TranscriptionProposal>(diagnostics.ToImmutable());
            }

            return Result.OkMulti(proposal);
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<TranscriptionProposal>([
                Diagnostic.Error(DiagnosticCodes.ContractInvalidJson, $"Invalid TranscriptionProposal JSON: {ex.Message}"),
            ]);
        }
    }

    internal static TranscriptionProposal? ReadProposalObject(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidJson, "TranscriptionProposal root must be a JSON object."));
            return null;
        }

        var requestId = ReadRequiredString(root, "requestId", diagnostics);
        var contractVersion = ReadRequiredString(root, "contractVersion", diagnostics);
        if (contractVersion is not null && !ContractVersions.IsMajorSupported(contractVersion, 1))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractUnsupportedVersion,
                $"Unsupported TranscriptionProposal contractVersion '{contractVersion}'. Expected 1.x.y."));
        }

        var catalogVersion = ReadRequiredString(root, "notationCatalogVersion", diagnostics);
        var providerId = ReadRequiredString(root, "providerId", diagnostics);
        var modelId = ReadRequiredString(root, "modelId", diagnostics);
        var hasLeading = ReadRequiredBool(root, "hasLeadingContext", diagnostics);

        var lines = ParseLines(root, diagnostics);
        var unknowns = ParseUnknowns(root, diagnostics);
        var propDiagnostics = ParseDiagnostics(root, diagnostics);
        double? confidence = root.TryGetProperty("confidence", out var cEl) && cEl.ValueKind == JsonValueKind.Number
            ? cEl.GetDouble()
            : null;

        if (confidence is < 0 or > 1 || (confidence is { } cv && !double.IsFinite(cv)))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, "Proposal confidence must be between 0 and 1."));
        }

        if (diagnostics.Count > 0 || requestId is null || contractVersion is null || catalogVersion is null ||
            providerId is null || modelId is null || hasLeading is null || lines is null || unknowns is null || propDiagnostics is null)
        {
            return null;
        }

        return new TranscriptionProposal(
            requestId,
            contractVersion,
            catalogVersion,
            providerId,
            modelId,
            hasLeading.Value,
            lines.Value,
            unknowns.Value,
            propDiagnostics.Value,
            confidence);
    }

    private static ImmutableArray<TranscriptionLineProposal>? ParseLines(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("lines", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required array 'lines'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<TranscriptionLineProposal>();
        foreach (var el in arr.EnumerateArray())
        {
            var lineIndex = ReadRequiredInt(el, "lineIndex", diagnostics);
            var clusters = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>();
            if (!el.TryGetProperty("clusters", out var cArr) || cArr.ValueKind != JsonValueKind.Array)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Line missing required array 'clusters'."));
            }
            else
            {
                foreach (var c in cArr.EnumerateArray())
                {
                    var orderIdx = ReadRequiredInt(c, "orderIndex", diagnostics);
                    var baseSign = ReadRequiredString(c, "baseSignId", diagnostics);
                    if (orderIdx is null || baseSign is null)
                    {
                        continue;
                    }

                    var comps = ImmutableArray.CreateBuilder<TranscriptionComponentProposal>();
                    if (c.TryGetProperty("components", out var compArr) && compArr.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var comp in compArr.EnumerateArray())
                        {
                            var sId = ReadRequiredString(comp, "signId", diagnostics);
                            var sRole = ReadRequiredEnum<SemanticRole>(comp, "semanticRole", diagnostics);
                            var aRole = ReadRequiredEnum<AnchorRole>(comp, "anchorRole", diagnostics);
                            if (sId is not null && sRole is not null && aRole is not null)
                            {
                                comps.Add(new TranscriptionComponentProposal(
                                    new SignId(sId),
                                    sRole.Value,
                                    aRole.Value,
                                    ParseOptionalBounds(comp, diagnostics)));
                            }
                        }
                    }

                    var lyrics = c.TryGetProperty("lyrics", out var lEl) && lEl.ValueKind == JsonValueKind.String
                        ? lEl.GetString()
                        : null;
                    IsonChange? ison = null;
                    if (c.TryGetProperty("isonChange", out var iEl) && iEl.ValueKind == JsonValueKind.Object)
                    {
                        var ikind = ReadRequiredEnum<IsonChangeKind>(iEl, "kind", diagnostics);
                        PitchDescriptor? pitch = null;
                        if (iEl.TryGetProperty("pitch", out var pEl) && pEl.ValueKind == JsonValueKind.Object)
                        {
                            var step = ReadRequiredString(pEl, "stepName", diagnostics);
                            if (step is not null)
                            {
                                var oct = pEl.TryGetProperty("octaveOffset", out var oEl) && oEl.ValueKind == JsonValueKind.Number ? oEl.GetInt32() : 0;
                                pitch = new PitchDescriptor(step, oct);
                            }
                        }

                        var sign = iEl.TryGetProperty("signId", out var sEl) && sEl.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(sEl.GetString())
                            ? new SignId(sEl.GetString()!)
                            : (SignId?)null;
                        if (ikind is not null)
                        {
                            ison = new IsonChange(ikind.Value, pitch, sign);
                        }
                    }

                    double? cConf = c.TryGetProperty("confidence", out var ccEl) && ccEl.ValueKind == JsonValueKind.Number
                        ? ccEl.GetDouble()
                        : null;
                    if (cConf is < 0 or > 1 || (cConf is { } ccv && !double.IsFinite(ccv)))
                    {
                        diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, "Cluster confidence must be between 0 and 1."));
                    }

                    clusters.Add(new TranscriptionClusterProposal(
                        orderIdx.Value,
                        new SignId(baseSign),
                        comps.ToImmutable(),
                        lyrics,
                        ison,
                        ParseOptionalBounds(c, diagnostics),
                        cConf));
                }
            }

            var martyrias = ImmutableArray.CreateBuilder<TranscriptionMartyriaProposal>();
            if (!el.TryGetProperty("martyrias", out var mArr) || mArr.ValueKind != JsonValueKind.Array)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Line missing required array 'martyrias'."));
            }
            else
            {
                foreach (var m in mArr.EnumerateArray())
                {
                    var orderIdx = ReadRequiredInt(m, "orderIndex", diagnostics);
                    var noteSign = ReadRequiredString(m, "noteSignId", diagnostics);
                    var role = ReadRequiredEnum<MartyriaRole>(m, "musicalRole", diagnostics);
                    PitchDescriptor? targetPitch = null;
                    if (m.TryGetProperty("targetPitch", out var tpEl) && tpEl.ValueKind == JsonValueKind.Object)
                    {
                        var step = ReadRequiredString(tpEl, "stepName", diagnostics);
                        if (step is not null)
                        {
                            var oct = tpEl.TryGetProperty("octaveOffset", out var oEl) && oEl.ValueKind == JsonValueKind.Number ? oEl.GetInt32() : 0;
                            targetPitch = new PitchDescriptor(step, oct);
                        }
                    }
                    else
                    {
                        diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Martyria missing required object 'targetPitch'."));
                    }

                    if (orderIdx is not null && noteSign is not null && role is not null && targetPitch is not null)
                    {
                        var modeSign = m.TryGetProperty("modeSignId", out var msEl) && msEl.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(msEl.GetString())
                            ? new SignId(msEl.GetString()!)
                            : (SignId?)null;
                        martyrias.Add(new TranscriptionMartyriaProposal(
                            orderIdx.Value,
                            new SignId(noteSign),
                            modeSign,
                            targetPitch,
                            role.Value,
                            ParseOptionalBounds(m, diagnostics)));
                    }
                }
            }

            if (lineIndex is not null)
            {
                builder.Add(new TranscriptionLineProposal(lineIndex.Value, clusters.ToImmutable(), martyrias.ToImmutable()));
            }
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<TranscriptionUnknown>? ParseUnknowns(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("unknowns", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required array 'unknowns'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<TranscriptionUnknown>();
        foreach (var el in arr.EnumerateArray())
        {
            var reason = ReadRequiredString(el, "reason", diagnostics);
            var bounds = ParseOptionalBounds(el, diagnostics);
            if (bounds is null)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "TranscriptionUnknown missing required 'bounds'."));
            }

            if (reason is not null && bounds is not null)
            {
                var cand = el.TryGetProperty("candidateText", out var cEl) && cEl.ValueKind == JsonValueKind.String ? cEl.GetString() : null;
                builder.Add(new TranscriptionUnknown(reason, bounds, cand));
            }
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<Diagnostic>? ParseDiagnostics(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("diagnostics", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required array 'diagnostics'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<Diagnostic>();
        foreach (var el in arr.EnumerateArray())
        {
            var code = ReadRequiredString(el, "code", diagnostics);
            var message = ReadRequiredString(el, "message", diagnostics);
            var sev = el.TryGetProperty("severity", out _)
                ? ReadRequiredEnum<DiagnosticSeverity>(el, "severity", diagnostics) ?? DiagnosticSeverity.Warning
                : DiagnosticSeverity.Warning;
            var sourceId = el.TryGetProperty("sourceId", out var sEl) && sEl.ValueKind == JsonValueKind.String ? sEl.GetString() : null;
            if (code is not null && message is not null)
            {
                builder.Add(new Diagnostic(code, message, sev, sourceId));
            }
        }

        return builder.ToImmutable();
    }

    private static void WriteOptionalBounds(Utf8JsonWriter w, string name, BoundingBox? bounds)
    {
        if (bounds is null)
        {
            w.WriteNull(name);
            return;
        }

        w.WritePropertyName(name);
        w.WriteStartObject();
        w.WriteNumber("x", bounds.X);
        w.WriteNumber("y", bounds.Y);
        w.WriteNumber("width", bounds.Width);
        w.WriteNumber("height", bounds.Height);
        w.WriteEndObject();
    }

    private static BoundingBox? ParseOptionalBounds(JsonElement parent, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!parent.TryGetProperty("bounds", out var bEl) || bEl.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (bEl.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, "Field 'bounds' must be an object or null."));
            return null;
        }

        if (bEl.TryGetProperty("x", out var x) && x.ValueKind == JsonValueKind.Number &&
            bEl.TryGetProperty("y", out var y) && y.ValueKind == JsonValueKind.Number &&
            bEl.TryGetProperty("width", out var w) && w.ValueKind == JsonValueKind.Number &&
            bEl.TryGetProperty("height", out var h) && h.ValueKind == JsonValueKind.Number)
        {
            return new BoundingBox(x.GetDouble(), y.GetDouble(), w.GetDouble(), h.GetDouble());
        }

        diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, "Field 'bounds' must contain numeric 'x', 'y', 'width', and 'height'."));
        return null;
    }

    private static string? ReadRequiredString(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Missing required string field '{propName}'."));
            return null;
        }

        var val = prop.GetString();
        if (string.IsNullOrWhiteSpace(val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, $"Field '{propName}' cannot be empty."));
            return null;
        }

        return val;
    }

    private static int? ReadRequiredInt(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind != JsonValueKind.Number || !prop.TryGetInt32(out var val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Missing required integer field '{propName}'."));
            return null;
        }

        return val;
    }

    private static double? ReadRequiredDouble(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind != JsonValueKind.Number)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Missing required numeric field '{propName}'."));
            return null;
        }

        return prop.GetDouble();
    }

    private static bool? ReadRequiredBool(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || (prop.ValueKind != JsonValueKind.True && prop.ValueKind != JsonValueKind.False))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Missing required boolean field '{propName}'."));
            return null;
        }

        return prop.GetBoolean();
    }

    private static TEnum? ReadRequiredEnum<TEnum>(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
        where TEnum : struct, Enum
    {
        var text = ReadRequiredString(obj, propName, diagnostics);
        if (text is null)
        {
            return null;
        }

        if (!Enum.TryParse<TEnum>(text, ignoreCase: true, out var val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, $"Invalid {typeof(TEnum).Name} value '{text}' for '{propName}'."));
            return null;
        }

        return val;
    }
}
