using System.Collections.Immutable;
using System.Text.Json;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Deterministic JSON serializer/deserializer for <see cref="BookDocument"/> using the v1 book-document schema.
/// </summary>
public static class BookDocumentJsonCodec
{
    public static string Serialize(BookDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            WriteDocument(writer, document);
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    public static Result<BookDocument, ImmutableArray<Diagnostic>> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<BookDocument>([
                Diagnostic.Error(DiagnosticCodes.ContractInvalidJson, "Document JSON cannot be empty."),
            ]);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            return ParseDocument(doc.RootElement);
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<BookDocument>([
                Diagnostic.Error(DiagnosticCodes.ContractInvalidJson, $"Invalid document JSON: {ex.Message}"),
            ]);
        }
    }

    private static void WriteDocument(Utf8JsonWriter w, BookDocument doc)
    {
        w.WriteStartObject();
        w.WriteString("schemaVersion", doc.SchemaVersion);
        w.WriteString("documentId", doc.DocumentId.Value);

        w.WritePropertyName("metadata");
        w.WriteStartObject();
        w.WriteString("title", doc.Metadata.Title);
        w.WriteString("subtitle", doc.Metadata.Subtitle);
        w.WriteString("composer", doc.Metadata.Composer);
        w.WriteString("author", doc.Metadata.Author);
        w.WriteString("primaryLanguage", doc.Metadata.PrimaryLanguage);
        w.WriteString("notes", doc.Metadata.Notes);
        w.WriteEndObject();

        w.WritePropertyName("pageSettings");
        w.WriteStartObject();
        w.WriteNumber("widthPt", doc.PageSettings.WidthPt);
        w.WriteNumber("heightPt", doc.PageSettings.HeightPt);
        w.WriteNumber("topMarginPt", doc.PageSettings.TopMarginPt);
        w.WriteNumber("bottomMarginPt", doc.PageSettings.BottomMarginPt);
        w.WriteNumber("innerMarginPt", doc.PageSettings.InnerMarginPt);
        w.WriteNumber("outerMarginPt", doc.PageSettings.OuterMarginPt);
        w.WriteBoolean("mirrorMargins", doc.PageSettings.MirrorMargins);
        w.WriteString("headerTemplate", doc.PageSettings.HeaderTemplate);
        w.WriteString("footerTemplate", doc.PageSettings.FooterTemplate);
        w.WriteBoolean("showPageNumbers", doc.PageSettings.ShowPageNumbers);
        w.WriteEndObject();

        WriteStyles(w, doc.Styles);

        w.WritePropertyName("musicSections");
        w.WriteStartArray();
        foreach (var sec in doc.MusicSections)
        {
            w.WriteStartObject();
            w.WriteString("id", sec.Id.Value);
            w.WriteString("name", sec.Name);
            WritePitch(w, "initialPitch", sec.InitialPitch);
            w.WritePropertyName("scaleProfile");
            w.WriteStartObject();
            w.WriteString("profileId", sec.ScaleProfile.ProfileId);
            w.WriteString("displayName", sec.ScaleProfile.DisplayName);
            w.WriteEndObject();
            w.WriteNumber("tempoBpm", sec.TempoBpm);
            w.WritePropertyName("isonPolicy");
            w.WriteStartObject();
            w.WriteBoolean("isEnabled", sec.IsonPolicy.IsEnabled);
            if (sec.IsonPolicy.InitialIsonPitch is not null)
            {
                WritePitch(w, "initialIsonPitch", sec.IsonPolicy.InitialIsonPitch);
            }
            else
            {
                w.WriteNull("initialIsonPitch");
            }

            w.WriteBoolean("allowImplicitStart", sec.IsonPolicy.AllowImplicitStart);
            w.WriteEndObject();
            w.WriteString("defaultMusicStyleId", sec.DefaultMusicStyleId?.Value);
            w.WriteString("defaultFontProfileId", sec.DefaultFontProfileId?.Value);
            w.WriteEndObject();
        }

        w.WriteEndArray();

        w.WritePropertyName("blocks");
        w.WriteStartArray();
        foreach (var block in doc.Blocks)
        {
            WriteBlock(w, block);
        }

        w.WriteEndArray();

        w.WritePropertyName("assets");
        w.WriteStartArray();
        foreach (var asset in doc.Assets)
        {
            w.WriteStartObject();
            w.WriteString("id", asset.Id.Value);
            w.WriteString("kind", asset.Kind.ToString());
            w.WriteString("relativePath", asset.RelativePath);
            w.WriteString("mediaType", asset.MediaType);
            w.WriteString("sha256", asset.Sha256);
            if (asset.ByteLength is { } len)
            {
                w.WriteNumber("byteLength", len);
            }
            else
            {
                w.WriteNull("byteLength");
            }

            w.WriteString("displayName", asset.DisplayName);
            w.WriteEndObject();
        }

        w.WriteEndArray();
        w.WriteEndObject();
    }

    private static void WriteStyles(Utf8JsonWriter w, DocumentStyles styles)
    {
        w.WritePropertyName("styles");
        w.WriteStartObject();
        w.WriteString("defaultParagraphStyleId", styles.DefaultParagraphStyleId.Value);
        w.WriteString("defaultTextStyleId", styles.DefaultTextStyleId.Value);
        w.WriteString("defaultMusicStyleId", styles.DefaultMusicStyleId.Value);

        w.WritePropertyName("paragraphStyles");
        w.WriteStartArray();
        foreach (var ps in styles.ParagraphStyles)
        {
            w.WriteStartObject();
            w.WriteString("id", ps.Id.Value);
            w.WriteString("name", ps.Name);
            w.WriteString("alignment", ps.Alignment.ToString());
            w.WriteNumber("lineHeightMultiplier", ps.LineHeightMultiplier);
            w.WriteNumber("spaceBeforePt", ps.SpaceBeforePt);
            w.WriteNumber("spaceAfterPt", ps.SpaceAfterPt);
            w.WriteNumber("firstLineIndentPt", ps.FirstLineIndentPt);
            w.WriteString("defaultTextStyleId", ps.DefaultTextStyleId?.Value);
            w.WriteString("defaultMusicStyleId", ps.DefaultMusicStyleId?.Value);
            if (ps.BasedOnStyleId is { } pBase)
            {
                w.WriteString("basedOnStyleId", pBase.Value);
                WritePropertyFlags(w, "overriddenProperties", ps.OverriddenProperties);
            }

            w.WriteEndObject();
        }

        w.WriteEndArray();

        w.WritePropertyName("textStyles");
        w.WriteStartArray();
        foreach (var ts in styles.TextStyles)
        {
            w.WriteStartObject();
            w.WriteString("id", ts.Id.Value);
            w.WriteString("name", ts.Name);
            w.WriteString("fontFamily", ts.FontFamily);
            w.WriteNumber("fontSizePt", ts.FontSizePt);
            w.WriteString("colorHex", ts.ColorHex);
            w.WriteBoolean("isBold", ts.IsBold);
            w.WriteBoolean("isItalic", ts.IsItalic);
            w.WriteBoolean("isUnderline", ts.IsUnderline);
            w.WriteString("language", ts.Language);
            if (ts.BasedOnStyleId is { } tBase)
            {
                w.WriteString("basedOnStyleId", tBase.Value);
                WritePropertyFlags(w, "overriddenProperties", ts.OverriddenProperties);
            }

            w.WriteEndObject();
        }

        w.WriteEndArray();

        w.WritePropertyName("musicStyles");
        w.WriteStartArray();
        foreach (var ms in styles.MusicStyles)
        {
            w.WriteStartObject();
            w.WriteString("id", ms.Id.Value);
            w.WriteString("name", ms.Name);
            w.WriteString("fontProfileId", ms.FontProfileId.Value);
            w.WriteNumber("fontSizePt", ms.FontSizePt);
            w.WriteString("primaryColorHex", ms.PrimaryColorHex);
            w.WriteString("rubricColorHex", ms.RubricColorHex);
            w.WriteNumber("clusterGapEm", ms.ClusterGapEm);
            w.WriteString("lyricsTextStyleId", ms.LyricsTextStyleId?.Value);
            if (ms.BasedOnStyleId is { } mBase)
            {
                w.WriteString("basedOnStyleId", mBase.Value);
                WritePropertyFlags(w, "overriddenProperties", ms.OverriddenProperties);
            }

            w.WriteEndObject();
        }

        w.WriteEndArray();
        w.WriteEndObject();
    }

    private static void WriteBlock(Utf8JsonWriter w, DocumentBlock block)
    {
        w.WriteStartObject();
        switch (block)
        {
            case FlowParagraph p:
                w.WriteString("kind", "FlowParagraph");
                w.WriteString("id", p.Id.Value);
                w.WriteString("paragraphStyleId", p.ParagraphStyleId.Value);
                if (p.HeadingLevel is { } hl)
                {
                    w.WriteNumber("headingLevel", hl);
                }
                else
                {
                    w.WriteNull("headingLevel");
                }

                w.WriteBoolean("keepWithNext", p.KeepWithNext);
                if (p.Alignment is { } paraAlign)
                {
                    w.WriteString("alignment", paraAlign.ToString());
                }

                w.WritePropertyName("inlines");
                w.WriteStartArray();
                foreach (var inline in p.Inlines)
                {
                    WriteInline(w, inline);
                }

                w.WriteEndArray();
                break;

            case DecorationBlock d:
                w.WriteString("kind", "DecorationBlock");
                w.WriteString("id", d.Id.Value);
                w.WriteString("assetId", d.AssetId.Value);
                w.WriteNumber("widthPt", d.WidthPt);
                w.WriteNumber("heightPt", d.HeightPt);
                w.WriteString("alignment", d.Alignment.ToString());
                w.WriteString("altText", d.AltText);
                break;

            case PageBreakBlock pb:
                w.WriteString("kind", "PageBreakBlock");
                w.WriteString("id", pb.Id.Value);
                break;

            case ChapterBreakBlock cb:
                w.WriteString("kind", "ChapterBreakBlock");
                w.WriteString("id", cb.Id.Value);
                w.WriteString("title", cb.Title);
                w.WriteString("pagePolicy", cb.PagePolicy.ToString());
                w.WriteBoolean("startsNewMusicSection", cb.StartsNewMusicSection);
                break;

            case TocBlock toc:
                w.WriteString("kind", "TocBlock");
                w.WriteString("id", toc.Id.Value);
                w.WriteString("title", toc.Title);
                w.WriteNumber("maxHeadingLevel", toc.MaxHeadingLevel);
                w.WriteBoolean("includePageNumbers", toc.IncludePageNumbers);
                break;
        }

        w.WriteEndObject();
    }

    private static void WriteInline(Utf8JsonWriter w, InlineNode inline)
    {
        w.WriteStartObject();
        switch (inline)
        {
            case TextRun tr:
                w.WriteString("kind", "TextRun");
                w.WriteString("id", tr.Id.Value);
                w.WriteString("text", tr.Text);
                w.WriteString("textStyleId", tr.TextStyleId.Value);
                break;

            case NeumeCluster nc:
                w.WriteString("kind", "NeumeCluster");
                w.WriteString("id", nc.Id.Value);
                w.WriteString("musicSectionId", nc.MusicSectionId.Value);
                w.WriteString("baseSignId", nc.BaseSignId.Value);
                w.WritePropertyName("components");
                w.WriteStartArray();
                foreach (var c in nc.Components)
                {
                    w.WriteStartObject();
                    w.WriteString("id", c.Id.Value);
                    w.WriteString("signId", c.SignId.Value);
                    w.WriteString("semanticRole", c.SemanticRole.ToString());
                    w.WriteString("anchorRole", c.AnchorRole.ToString());
                    if (c.AddedBeats is { } addedBeats)
                    {
                        w.WriteNumber("addedBeats", addedBeats);
                    }

                    w.WriteEndObject();
                }

                w.WriteEndArray();
                if (nc.Lyrics is not null)
                {
                    w.WritePropertyName("lyrics");
                    w.WriteStartObject();
                    w.WriteString("text", nc.Lyrics.Text);
                    w.WriteString("textStyleId", nc.Lyrics.TextStyleId?.Value);
                    w.WriteString("language", nc.Lyrics.Language);
                    w.WriteEndObject();
                }
                else
                {
                    w.WriteNull("lyrics");
                }

                if (nc.IsonChange is not null)
                {
                    WriteIsonChange(w, "isonChange", nc.IsonChange);
                }
                else
                {
                    w.WriteNull("isonChange");
                }

                w.WriteString("musicFontProfileId", nc.MusicFontProfileId.Value);
                w.WriteString("musicStyleId", nc.MusicStyleId?.Value);
                WriteVisualOverrides(w, "visualOverrides", nc.VisualOverrides);
                break;

            case MartyriaNode m:
                w.WriteString("kind", "MartyriaNode");
                w.WriteString("id", m.Id.Value);
                w.WriteString("musicSectionId", m.MusicSectionId.Value);
                w.WriteString("noteSignId", m.NoteSignId.Value);
                w.WriteString("modeSignId", m.ModeSignId?.Value);
                WritePitch(w, "targetPitch", m.TargetPitch);
                w.WriteString("musicalRole", m.MusicalRole.ToString());
                w.WriteString("musicStyleId", m.MusicStyleId.Value);
                w.WriteString("musicFontProfileId", m.MusicFontProfileId.Value);
                WriteVisualOverrides(w, "visualOverrides", m.VisualOverrides);
                break;

            case MusicContextNode mc:
                w.WriteString("kind", "MusicContextNode");
                w.WriteString("id", mc.Id.Value);
                w.WriteString("musicSectionId", mc.MusicSectionId.Value);
                w.WriteString("changeKind", mc.ChangeKind.ToString());
                if (mc.Pitch is not null)
                {
                    WritePitch(w, "pitch", mc.Pitch);
                }
                else
                {
                    w.WriteNull("pitch");
                }

                if (mc.ScaleProfile is not null)
                {
                    w.WritePropertyName("scaleProfile");
                    w.WriteStartObject();
                    w.WriteString("profileId", mc.ScaleProfile.ProfileId);
                    w.WriteString("displayName", mc.ScaleProfile.DisplayName);
                    w.WriteEndObject();
                }
                else
                {
                    w.WriteNull("scaleProfile");
                }

                if (mc.TempoBpm is { } bpm)
                {
                    w.WriteNumber("tempoBpm", bpm);
                }
                else
                {
                    w.WriteNull("tempoBpm");
                }

                if (mc.IsonChange is not null)
                {
                    WriteIsonChange(w, "isonChange", mc.IsonChange);
                }
                else
                {
                    w.WriteNull("isonChange");
                }

                w.WriteString("visibleSignId", mc.VisibleSignId?.Value);
                break;

            case InlineImage img:
                w.WriteString("kind", "InlineImage");
                w.WriteString("id", img.Id.Value);
                w.WriteString("assetId", img.AssetId.Value);
                w.WriteNumber("widthPt", img.WidthPt);
                w.WriteNumber("heightPt", img.HeightPt);
                w.WriteString("alignment", img.Alignment.ToString());
                w.WriteString("altText", img.AltText);
                break;

            case SoftLineBreak sb:
                w.WriteString("kind", "SoftLineBreak");
                w.WriteString("id", sb.Id.Value);
                break;
        }

        w.WriteEndObject();
    }

    private static void WritePitch(Utf8JsonWriter w, string propName, PitchDescriptor pitch)
    {
        w.WritePropertyName(propName);
        w.WriteStartObject();
        w.WriteString("stepName", pitch.StepName);
        w.WriteNumber("octaveOffset", pitch.OctaveOffset);
        if (pitch.ReferenceHz is { } hz)
        {
            w.WriteNumber("referenceHz", hz);
        }
        else
        {
            w.WriteNull("referenceHz");
        }

        w.WriteEndObject();
    }

    private static void WriteIsonChange(Utf8JsonWriter w, string propName, IsonChange ison)
    {
        w.WritePropertyName(propName);
        w.WriteStartObject();
        w.WriteString("kind", ison.Kind.ToString());
        if (ison.Pitch is not null)
        {
            WritePitch(w, "pitch", ison.Pitch);
        }
        else
        {
            w.WriteNull("pitch");
        }

        w.WriteString("signId", ison.SignId?.Value);
        w.WriteEndObject();
    }

    private static void WriteVisualOverrides(Utf8JsonWriter w, string propName, VisualOverrides vo)
    {
        w.WritePropertyName(propName);
        w.WriteStartObject();
        WriteOffset(w, "baseOffsetEm", vo.BaseOffsetEm);
        WriteOffset(w, "lyricsOffsetEm", vo.LyricsOffsetEm);
        WriteOffset(w, "isonOffsetEm", vo.IsonOffsetEm);
        w.WriteNumber("extraSpaceBeforeEm", vo.ExtraSpaceBeforeEm);
        w.WriteNumber("extraSpaceAfterEm", vo.ExtraSpaceAfterEm);
        w.WritePropertyName("componentOverrides");
        w.WriteStartArray();
        foreach (var co in vo.ComponentOverrides)
        {
            w.WriteStartObject();
            w.WriteString("componentId", co.ComponentId.Value);
            WriteOffset(w, "offsetEm", co.OffsetEm);
            w.WriteString("colorHexOverride", co.ColorHexOverride);
            w.WriteEndObject();
        }

        w.WriteEndArray();
        w.WriteEndObject();
    }

    private static void WriteOffset(Utf8JsonWriter w, string propName, OffsetEm offset)
    {
        w.WritePropertyName(propName);
        w.WriteStartObject();
        w.WriteNumber("x", offset.X);
        w.WriteNumber("y", offset.Y);
        w.WriteEndObject();
    }

    private static Result<BookDocument, ImmutableArray<Diagnostic>> ParseDocument(JsonElement root)
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (root.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidJson, "Document root must be a JSON object."));
            return Result.FailMulti<BookDocument>(diagnostics.ToImmutable());
        }

        var schemaVersion = ReadRequiredString(root, "schemaVersion", diagnostics);
        if (schemaVersion is not null && !ContractVersions.IsMajorSupported(schemaVersion, 1))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractUnsupportedVersion,
                $"Unsupported BookDocument schemaVersion '{schemaVersion}'. Expected 1.x.y."));
        }

        var docIdText = ReadRequiredString(root, "documentId", diagnostics);
        var metadata = ParseMetadata(root, diagnostics);
        var pageSettings = ParsePageSettings(root, diagnostics);
        var styles = ParseStyles(root, diagnostics);
        var sections = ParseMusicSections(root, diagnostics);
        var blocks = ParseBlocks(root, diagnostics);
        var assets = ParseAssets(root, diagnostics);

        if (diagnostics.Count > 0)
        {
            return Result.FailMulti<BookDocument>(diagnostics.ToImmutable());
        }

        return Result.OkMulti(new BookDocument(
            schemaVersion!,
            new DocumentId(docIdText!),
            metadata!,
            pageSettings!,
            styles!,
            sections!.Value,
            blocks!.Value,
            assets!.Value));
    }

    private static DocumentMetadata? ParseMetadata(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("metadata", out var m) || m.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required object 'metadata'."));
            return null;
        }

        var title = ReadRequiredStringAllowEmpty(m, "title", diagnostics);
        var lang = ReadRequiredString(m, "primaryLanguage", diagnostics);
        if (title is null || lang is null)
        {
            return null;
        }

        return new DocumentMetadata(
            title,
            ReadOptionalString(m, "subtitle"),
            ReadOptionalString(m, "composer"),
            ReadOptionalString(m, "author"),
            lang,
            ReadOptionalString(m, "notes"));
    }

    private static PageSettings? ParsePageSettings(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("pageSettings", out var p) || p.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required object 'pageSettings'."));
            return null;
        }

        var w = ReadRequiredDouble(p, "widthPt", diagnostics);
        var h = ReadRequiredDouble(p, "heightPt", diagnostics);
        var top = ReadRequiredDouble(p, "topMarginPt", diagnostics);
        var bottom = ReadRequiredDouble(p, "bottomMarginPt", diagnostics);
        var inner = ReadRequiredDouble(p, "innerMarginPt", diagnostics);
        var outer = ReadRequiredDouble(p, "outerMarginPt", diagnostics);
        if (w is null || h is null || top is null || bottom is null || inner is null || outer is null)
        {
            return null;
        }

        return new PageSettings(
            w.Value,
            h.Value,
            top.Value,
            bottom.Value,
            inner.Value,
            outer.Value,
            ReadOptionalBool(p, "mirrorMargins", false),
            ReadOptionalString(p, "headerTemplate"),
            ReadOptionalString(p, "footerTemplate"),
            ReadOptionalBool(p, "showPageNumbers", true));
    }

    private static DocumentStyles? ParseStyles(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("styles", out var s) || s.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required object 'styles'."));
            return null;
        }

        var defPara = ReadRequiredString(s, "defaultParagraphStyleId", diagnostics);
        var defText = ReadRequiredString(s, "defaultTextStyleId", diagnostics);
        var defMusic = ReadRequiredString(s, "defaultMusicStyleId", diagnostics);

        if (!s.TryGetProperty("paragraphStyles", out var pArr) || pArr.ValueKind != JsonValueKind.Array ||
            !s.TryGetProperty("textStyles", out var tArr) || tArr.ValueKind != JsonValueKind.Array ||
            !s.TryGetProperty("musicStyles", out var mArr) || mArr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Styles object must contain paragraphStyles, textStyles, and musicStyles arrays."));
            return null;
        }

        var pStyles = ImmutableArray.CreateBuilder<ParagraphStyle>();
        foreach (var el in pArr.EnumerateArray())
        {
            var id = ReadRequiredString(el, "id", diagnostics);
            var name = ReadRequiredString(el, "name", diagnostics);
            var align = ReadRequiredEnum<ParagraphAlignment>(el, "alignment", diagnostics);
            if (id is null || name is null || align is null)
            {
                continue;
            }

            var pBasedOn = ReadOptionalId(el, "basedOnStyleId", static v => new StyleId(v));
            var pOverrides = ReadOptionalPropertyFlags<ParagraphStyleProperty>(el, "overriddenProperties", pBasedOn.HasValue ? ParagraphStyleProperty.None : ParagraphStyleProperty.All);
            pStyles.Add(new ParagraphStyle(
                new StyleId(id),
                name,
                align.Value,
                ReadOptionalDouble(el, "lineHeightMultiplier", 1.35),
                ReadOptionalDouble(el, "spaceBeforePt", 0.0),
                ReadOptionalDouble(el, "spaceAfterPt", 6.0),
                ReadOptionalDouble(el, "firstLineIndentPt", 0.0),
                ReadOptionalId(el, "defaultTextStyleId", static v => new StyleId(v)),
                ReadOptionalId(el, "defaultMusicStyleId", static v => new StyleId(v)),
                pBasedOn,
                pOverrides));
        }

        var tStyles = ImmutableArray.CreateBuilder<TextStyle>();
        foreach (var el in tArr.EnumerateArray())
        {
            var id = ReadRequiredString(el, "id", diagnostics);
            var name = ReadRequiredString(el, "name", diagnostics);
            var font = ReadRequiredString(el, "fontFamily", diagnostics);
            var size = ReadRequiredDouble(el, "fontSizePt", diagnostics);
            var color = ReadRequiredString(el, "colorHex", diagnostics);
            if (id is null || name is null || font is null || size is null || color is null)
            {
                continue;
            }

            var tBasedOn = ReadOptionalId(el, "basedOnStyleId", static v => new StyleId(v));
            var tOverrides = ReadOptionalPropertyFlags<TextStyleProperty>(el, "overriddenProperties", tBasedOn.HasValue ? TextStyleProperty.None : TextStyleProperty.All);
            tStyles.Add(new TextStyle(
                new StyleId(id),
                name,
                font,
                size.Value,
                color,
                ReadOptionalBool(el, "isBold", false),
                ReadOptionalBool(el, "isItalic", false),
                ReadOptionalBool(el, "isUnderline", false),
                ReadOptionalString(el, "language"),
                tBasedOn,
                tOverrides));
        }

        var mStyles = ImmutableArray.CreateBuilder<MusicStyle>();
        foreach (var el in mArr.EnumerateArray())
        {
            var id = ReadRequiredString(el, "id", diagnostics);
            var name = ReadRequiredString(el, "name", diagnostics);
            var fp = ReadRequiredString(el, "fontProfileId", diagnostics);
            var size = ReadRequiredDouble(el, "fontSizePt", diagnostics);
            if (id is null || name is null || fp is null || size is null)
            {
                continue;
            }

            var mBasedOn = ReadOptionalId(el, "basedOnStyleId", static v => new StyleId(v));
            var mOverrides = ReadOptionalPropertyFlags<MusicStyleProperty>(el, "overriddenProperties", mBasedOn.HasValue ? MusicStyleProperty.None : MusicStyleProperty.All);
            mStyles.Add(new MusicStyle(
                new StyleId(id),
                name,
                new FontProfileId(fp),
                size.Value,
                ReadOptionalString(el, "primaryColorHex") ?? "#111111",
                ReadOptionalString(el, "rubricColorHex") ?? "#B3261E",
                ReadOptionalDouble(el, "clusterGapEm", 0.25),
                ReadOptionalId(el, "lyricsTextStyleId", static v => new StyleId(v)),
                mBasedOn,
                mOverrides));
        }

        if (defPara is null || defText is null || defMusic is null)
        {
            return null;
        }

        return new DocumentStyles(
            pStyles.ToImmutable(),
            tStyles.ToImmutable(),
            mStyles.ToImmutable(),
            new StyleId(defPara),
            new StyleId(defText),
            new StyleId(defMusic));
    }

    private static ImmutableArray<MusicSection>? ParseMusicSections(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("musicSections", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required array 'musicSections'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<MusicSection>();
        foreach (var el in arr.EnumerateArray())
        {
            var id = ReadRequiredString(el, "id", diagnostics);
            var name = ReadRequiredString(el, "name", diagnostics);
            var pitch = ParsePitch(el, "initialPitch", diagnostics);
            var tempo = ReadRequiredDouble(el, "tempoBpm", diagnostics);

            ScaleProfileRef? scaleProfile = null;
            if (el.TryGetProperty("scaleProfile", out var sp) && sp.ValueKind == JsonValueKind.Object)
            {
                var pid = ReadRequiredString(sp, "profileId", diagnostics);
                if (pid is not null)
                {
                    scaleProfile = new ScaleProfileRef(pid, ReadOptionalString(sp, "displayName"));
                }
            }
            else
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required object 'scaleProfile'."));
            }

            IsonPolicy? isonPolicy = null;
            if (el.TryGetProperty("isonPolicy", out var ip) && ip.ValueKind == JsonValueKind.Object)
            {
                var enabled = ReadOptionalBool(ip, "isEnabled", true);
                var initIson = ip.TryGetProperty("initialIsonPitch", out var iip) && iip.ValueKind == JsonValueKind.Object
                    ? ParsePitchDirect(iip, diagnostics)
                    : null;
                isonPolicy = new IsonPolicy(enabled, initIson, ReadOptionalBool(ip, "allowImplicitStart", false));
            }

            if (id is null || name is null || pitch is null || scaleProfile is null || tempo is null)
            {
                continue;
            }

            builder.Add(new MusicSection(
                new MusicSectionId(id),
                name,
                pitch,
                scaleProfile,
                tempo.Value,
                isonPolicy,
                ReadOptionalId(el, "defaultMusicStyleId", static v => new StyleId(v)),
                ReadOptionalId(el, "defaultFontProfileId", static v => new FontProfileId(v))));
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<DocumentBlock>? ParseBlocks(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("blocks", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required array 'blocks'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<DocumentBlock>();
        foreach (var el in arr.EnumerateArray())
        {
            var kind = ReadRequiredString(el, "kind", diagnostics);
            var id = ReadRequiredString(el, "id", diagnostics);
            if (kind is null || id is null)
            {
                continue;
            }

            switch (kind)
            {
                case "FlowParagraph":
                    var pStyle = ReadRequiredString(el, "paragraphStyleId", diagnostics);
                    if (pStyle is null)
                    {
                        continue;
                    }

                    int? headingLevel = el.TryGetProperty("headingLevel", out var hl) && hl.ValueKind == JsonValueKind.Number
                        ? hl.GetInt32()
                        : null;
                    var inlines = ParseInlines(el, diagnostics);
                    if (inlines is null)
                    {
                        continue;
                    }

                    ParagraphAlignment? paraAlignment = el.TryGetProperty("alignment", out var paEl) && paEl.ValueKind == JsonValueKind.String
                        && Enum.TryParse<ParagraphAlignment>(paEl.GetString(), ignoreCase: true, out var parsedParaAlign)
                        ? parsedParaAlign
                        : null;

                    builder.Add(new FlowParagraph(
                        new BlockId(id),
                        new StyleId(pStyle),
                        headingLevel,
                        ReadOptionalBool(el, "keepWithNext", false),
                        inlines.Value,
                        paraAlignment));
                    break;

                case "DecorationBlock":
                    var assetId = ReadRequiredString(el, "assetId", diagnostics);
                    var w = ReadRequiredDouble(el, "widthPt", diagnostics);
                    var h = ReadRequiredDouble(el, "heightPt", diagnostics);
                    if (assetId is null || w is null || h is null)
                    {
                        continue;
                    }

                    var align = el.TryGetProperty("alignment", out _)
                        ? ReadRequiredEnum<ParagraphAlignment>(el, "alignment", diagnostics) ?? ParagraphAlignment.Center
                        : ParagraphAlignment.Center;
                    builder.Add(new DecorationBlock(new BlockId(id), new AssetId(assetId), w.Value, h.Value, align, ReadOptionalString(el, "altText")));
                    break;

                case "PageBreakBlock":
                    builder.Add(new PageBreakBlock(new BlockId(id)));
                    break;

                case "ChapterBreakBlock":
                    var policy = el.TryGetProperty("pagePolicy", out _)
                        ? ReadRequiredEnum<ChapterPagePolicy>(el, "pagePolicy", diagnostics) ?? ChapterPagePolicy.NextPage
                        : ChapterPagePolicy.NextPage;
                    builder.Add(new ChapterBreakBlock(
                        new BlockId(id),
                        ReadOptionalString(el, "title"),
                        policy,
                        ReadOptionalBool(el, "startsNewMusicSection", false)));
                    break;

                case "TocBlock":
                    var title = ReadRequiredString(el, "title", diagnostics);
                    if (title is null)
                    {
                        continue;
                    }

                    var maxLvl = el.TryGetProperty("maxHeadingLevel", out var ml) && ml.ValueKind == JsonValueKind.Number ? ml.GetInt32() : 3;
                    builder.Add(new TocBlock(new BlockId(id), title, maxLvl, ReadOptionalBool(el, "includePageNumbers", true)));
                    break;

                default:
                    diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, $"Unknown block kind '{kind}'.", id));
                    break;
            }
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<InlineNode>? ParseInlines(JsonElement parent, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!parent.TryGetProperty("inlines", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "FlowParagraph missing required array 'inlines'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<InlineNode>();
        foreach (var el in arr.EnumerateArray())
        {
            var kind = ReadRequiredString(el, "kind", diagnostics);
            var id = ReadRequiredString(el, "id", diagnostics);
            if (kind is null || id is null)
            {
                continue;
            }

            switch (kind)
            {
                case "TextRun":
                    var text = ReadRequiredStringAllowEmpty(el, "text", diagnostics);
                    var tsId = ReadRequiredString(el, "textStyleId", diagnostics);
                    if (text is not null && tsId is not null)
                    {
                        builder.Add(new TextRun(new InlineId(id), text, new StyleId(tsId)));
                    }

                    break;

                case "NeumeCluster":
                    var secId = ReadRequiredString(el, "musicSectionId", diagnostics);
                    var baseSign = ReadRequiredString(el, "baseSignId", diagnostics);
                    if (secId is null || baseSign is null)
                    {
                        continue;
                    }

                    var components = ImmutableArray.CreateBuilder<SignComponent>();
                    if (el.TryGetProperty("components", out var compArr) && compArr.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var c in compArr.EnumerateArray())
                        {
                            var cid = ReadRequiredString(c, "id", diagnostics);
                            var sid = ReadRequiredString(c, "signId", diagnostics);
                            var sRole = ReadRequiredEnum<SemanticRole>(c, "semanticRole", diagnostics);
                            var aRole = ReadRequiredEnum<AnchorRole>(c, "anchorRole", diagnostics);
                            var addedBeats = ReadOptionalInt(c, "addedBeats", diagnostics);
                            if (cid is not null && sid is not null && sRole is not null && aRole is not null)
                            {
                                components.Add(new SignComponent(new ComponentId(cid), new SignId(sid), sRole.Value, aRole.Value, addedBeats));
                            }
                        }
                    }

                    LyricsAttachment? lyrics = null;
                    if (el.TryGetProperty("lyrics", out var lyrEl) && lyrEl.ValueKind == JsonValueKind.Object)
                    {
                        var lText = ReadRequiredStringAllowEmpty(lyrEl, "text", diagnostics);
                        if (lText is not null)
                        {
                            lyrics = new LyricsAttachment(
                                lText,
                                ReadOptionalId(lyrEl, "textStyleId", static v => new StyleId(v)),
                                ReadOptionalString(lyrEl, "language"));
                        }
                    }

                    IsonChange? ison = null;
                    if (el.TryGetProperty("isonChange", out var isonEl) && isonEl.ValueKind == JsonValueKind.Object)
                    {
                        ison = ParseIsonChange(isonEl, diagnostics);
                    }

                    var fpId = ReadOptionalId(el, "musicFontProfileId", static v => new FontProfileId(v)) ?? FontProfileId.DefaultEzPsaltica;
                    var msId = ReadOptionalId(el, "musicStyleId", static v => new StyleId(v));
                    var vo = el.TryGetProperty("visualOverrides", out var voEl) && voEl.ValueKind == JsonValueKind.Object
                        ? ParseVisualOverrides(voEl, diagnostics)
                        : VisualOverrides.None;

                    builder.Add(new NeumeCluster(
                        new InlineId(id),
                        new MusicSectionId(secId),
                        new SignId(baseSign),
                        components.ToImmutable(),
                        lyrics,
                        ison,
                        fpId,
                        msId,
                        vo));
                    break;

                case "MartyriaNode":
                    var mSec = ReadRequiredString(el, "musicSectionId", diagnostics);
                    var nSign = ReadRequiredString(el, "noteSignId", diagnostics);
                    var targetPitch = ParsePitch(el, "targetPitch", diagnostics);
                    var role = ReadRequiredEnum<MartyriaRole>(el, "musicalRole", diagnostics);
                    var styleId = ReadRequiredString(el, "musicStyleId", diagnostics);
                    if (mSec is null || nSign is null || targetPitch is null || role is null || styleId is null)
                    {
                        continue;
                    }

                    builder.Add(new MartyriaNode(
                        new InlineId(id),
                        new MusicSectionId(mSec),
                        new SignId(nSign),
                        ReadOptionalId(el, "modeSignId", static v => new SignId(v)),
                        targetPitch,
                        role.Value,
                        new StyleId(styleId),
                        ReadOptionalId(el, "musicFontProfileId", static v => new FontProfileId(v)),
                        el.TryGetProperty("visualOverrides", out var mVoEl) && mVoEl.ValueKind == JsonValueKind.Object
                            ? ParseVisualOverrides(mVoEl, diagnostics)
                            : VisualOverrides.None));
                    break;

                case "MusicContextNode":
                    var cSec = ReadRequiredString(el, "musicSectionId", diagnostics);
                    var cKind = ReadRequiredEnum<MusicContextChangeKind>(el, "changeKind", diagnostics);
                    if (cSec is null || cKind is null)
                    {
                        continue;
                    }

                    PitchDescriptor? cPitch = el.TryGetProperty("pitch", out var cpEl) && cpEl.ValueKind == JsonValueKind.Object
                        ? ParsePitchDirect(cpEl, diagnostics)
                        : null;
                    ScaleProfileRef? cScale = null;
                    if (el.TryGetProperty("scaleProfile", out var csEl) && csEl.ValueKind == JsonValueKind.Object)
                    {
                        var pid = ReadRequiredString(csEl, "profileId", diagnostics);
                        if (pid is not null)
                        {
                            cScale = new ScaleProfileRef(pid, ReadOptionalString(csEl, "displayName"));
                        }
                    }

                    double? cTempo = el.TryGetProperty("tempoBpm", out var ctEl) && ctEl.ValueKind == JsonValueKind.Number
                        ? ctEl.GetDouble()
                        : null;
                    IsonChange? cIson = el.TryGetProperty("isonChange", out var ciEl) && ciEl.ValueKind == JsonValueKind.Object
                        ? ParseIsonChange(ciEl, diagnostics)
                        : null;

                    builder.Add(new MusicContextNode(
                        new InlineId(id),
                        new MusicSectionId(cSec),
                        cKind.Value,
                        cPitch,
                        cScale,
                        cTempo,
                        cIson,
                        ReadOptionalId(el, "visibleSignId", static v => new SignId(v))));
                    break;

                case "InlineImage":
                    var imgAsset = ReadRequiredString(el, "assetId", diagnostics);
                    var iw = ReadRequiredDouble(el, "widthPt", diagnostics);
                    var ih = ReadRequiredDouble(el, "heightPt", diagnostics);
                    if (imgAsset is null || iw is null || ih is null)
                    {
                        continue;
                    }

                    var iAlign = el.TryGetProperty("alignment", out _)
                        ? ReadRequiredEnum<InlineVerticalAlignment>(el, "alignment", diagnostics) ?? InlineVerticalAlignment.Baseline
                        : InlineVerticalAlignment.Baseline;
                    builder.Add(new InlineImage(new InlineId(id), new AssetId(imgAsset), iw.Value, ih.Value, iAlign, ReadOptionalString(el, "altText")));
                    break;

                case "SoftLineBreak":
                    builder.Add(new SoftLineBreak(new InlineId(id)));
                    break;

                default:
                    diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, $"Unknown inline kind '{kind}'.", id));
                    break;
            }
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<AssetReference>? ParseAssets(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("assets", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required array 'assets'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<AssetReference>();
        foreach (var el in arr.EnumerateArray())
        {
            var id = ReadRequiredString(el, "id", diagnostics);
            var kind = ReadRequiredEnum<AssetKind>(el, "kind", diagnostics);
            var path = ReadRequiredString(el, "relativePath", diagnostics);
            var media = ReadRequiredString(el, "mediaType", diagnostics);
            if (id is null || kind is null || path is null || media is null)
            {
                continue;
            }

            long? len = el.TryGetProperty("byteLength", out var bl) && bl.ValueKind == JsonValueKind.Number
                ? bl.GetInt64()
                : null;
            builder.Add(new AssetReference(
                new AssetId(id),
                kind.Value,
                path,
                media,
                ReadOptionalString(el, "sha256"),
                len,
                ReadOptionalString(el, "displayName")));
        }

        return builder.ToImmutable();
    }

    private static PitchDescriptor? ParsePitch(JsonElement parent, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!parent.TryGetProperty(propName, out var el) || el.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Missing required object '{propName}'."));
            return null;
        }

        return ParsePitchDirect(el, diagnostics);
    }

    private static PitchDescriptor? ParsePitchDirect(JsonElement el, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var step = ReadRequiredString(el, "stepName", diagnostics);
        if (step is null)
        {
            return null;
        }

        var octave = el.TryGetProperty("octaveOffset", out var oct) && oct.ValueKind == JsonValueKind.Number ? oct.GetInt32() : 0;
        double? hz = el.TryGetProperty("referenceHz", out var hzEl) && hzEl.ValueKind == JsonValueKind.Number ? hzEl.GetDouble() : null;
        return new PitchDescriptor(step, octave, hz);
    }

    private static IsonChange? ParseIsonChange(JsonElement el, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var kind = ReadRequiredEnum<IsonChangeKind>(el, "kind", diagnostics);
        if (kind is null)
        {
            return null;
        }

        PitchDescriptor? pitch = el.TryGetProperty("pitch", out var pEl) && pEl.ValueKind == JsonValueKind.Object
            ? ParsePitchDirect(pEl, diagnostics)
            : null;
        var signId = ReadOptionalId(el, "signId", static v => new SignId(v));
        return new IsonChange(kind.Value, pitch, signId);
    }

    private static VisualOverrides ParseVisualOverrides(JsonElement el, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var baseOff = ParseOffset(el, "baseOffsetEm");
        var lyricsOff = ParseOffset(el, "lyricsOffsetEm");
        var isonOff = ParseOffset(el, "isonOffsetEm");
        var before = ReadOptionalDouble(el, "extraSpaceBeforeEm", 0.0);
        var after = ReadOptionalDouble(el, "extraSpaceAfterEm", 0.0);

        var comps = ImmutableArray.CreateBuilder<ComponentVisualOverride>();
        if (el.TryGetProperty("componentOverrides", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var co in arr.EnumerateArray())
            {
                var cid = ReadRequiredString(co, "componentId", diagnostics);
                if (cid is null)
                {
                    continue;
                }

                comps.Add(new ComponentVisualOverride(
                    new ComponentId(cid),
                    ParseOffset(co, "offsetEm"),
                    ReadOptionalString(co, "colorHexOverride")));
            }
        }

        return new VisualOverrides(baseOff, lyricsOff, isonOff, before, after, comps.ToImmutable());
    }

    private static OffsetEm ParseOffset(JsonElement parent, string propName)
    {
        if (!parent.TryGetProperty(propName, out var el) || el.ValueKind != JsonValueKind.Object)
        {
            return OffsetEm.Zero;
        }

        return new OffsetEm(ReadOptionalDouble(el, "x", 0.0), ReadOptionalDouble(el, "y", 0.0));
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

    private static string? ReadRequiredStringAllowEmpty(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Missing required string field '{propName}'."));
            return null;
        }

        return prop.GetString() ?? string.Empty;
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

    private static void WritePropertyFlags<TEnum>(Utf8JsonWriter w, string propName, TEnum flags)
        where TEnum : struct, Enum
    {
        w.WritePropertyName(propName);
        w.WriteStartArray();
        var numeric = Convert.ToInt32(flags, System.Globalization.CultureInfo.InvariantCulture);
        foreach (var value in Enum.GetValues<TEnum>())
        {
            var bit = Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
            if (bit == 0)
            {
                continue;
            }

            if ((numeric & bit) == bit && (bit & (bit - 1)) == 0)
            {
                w.WriteStringValue(value.ToString());
            }
        }

        w.WriteEndArray();
    }

    private static TEnum ReadOptionalPropertyFlags<TEnum>(JsonElement obj, string propName, TEnum defaultValue)
        where TEnum : struct, Enum
    {
        if (!obj.TryGetProperty(propName, out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return defaultValue;
        }

        var combined = 0;
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String &&
                Enum.TryParse<TEnum>(item.GetString(), ignoreCase: true, out var flag))
            {
                combined |= Convert.ToInt32(flag, System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        return (TEnum)Enum.ToObject(typeof(TEnum), combined);
    }

    private static string? ReadOptionalString(JsonElement obj, string propName)
        => obj.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;

    private static TId? ReadOptionalId<TId>(JsonElement obj, string propName, Func<string, TId> factory)
        where TId : struct
    {
        var str = ReadOptionalString(obj, propName);
        return string.IsNullOrWhiteSpace(str) ? null : factory(str);
    }

    private static double ReadOptionalDouble(JsonElement obj, string propName, double defaultValue)
        => obj.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.Number
            ? prop.GetDouble()
            : defaultValue;

    private static bool ReadOptionalBool(JsonElement obj, string propName, bool defaultValue)
        => obj.TryGetProperty(propName, out var prop) && (prop.ValueKind == JsonValueKind.True || prop.ValueKind == JsonValueKind.False)
            ? prop.GetBoolean()
            : defaultValue;

    private static int? ReadOptionalInt(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var value))
        {
            return value;
        }

        diagnostics.Add(Diagnostic.Error(
            DiagnosticCodes.ContractInvalidFieldValue,
            $"Field '{propName}' must be an integer.",
            propName));
        return null;
    }
}
