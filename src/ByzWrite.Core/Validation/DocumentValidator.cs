using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Core.Validation;

/// <summary>
/// Pure semantic validator for <see cref="BookDocument"/> and <see cref="DocumentSnapshot"/> against a <see cref="NotationCatalog"/>.
/// Never mutates or repairs the input document.
/// </summary>
public static class DocumentValidator
{
    public static ImmutableArray<Diagnostic> Validate(DocumentSnapshot snapshot, NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(catalog);

        return Validate(snapshot.Document, catalog);
    }

    public static ImmutableArray<Diagnostic> Validate(BookDocument document, NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(catalog);

        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        ValidateDocumentHeaderAndSettings(document, diagnostics);
        var (paragraphStyleIds, textStyleIds, musicStyleIds) = ValidateStyles(document.Styles, diagnostics);
        var sectionIds = ValidateMusicSections(document.MusicSections, musicStyleIds, diagnostics);
        var assetIds = ValidateAssets(document.Assets, diagnostics);

        ValidateBlocksAndContiguity(
            document,
            catalog,
            paragraphStyleIds,
            textStyleIds,
            musicStyleIds,
            sectionIds,
            assetIds,
            diagnostics);

        return diagnostics.ToImmutable();
    }

    private static void ValidateDocumentHeaderAndSettings(
        BookDocument document,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var versionParts = document.SchemaVersion.Split('.');
        if (versionParts.Length != 3 || !int.TryParse(versionParts[0], out var major) || major != 1)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.DocUnsupportedSchemaVersion,
                $"Unsupported document schemaVersion '{document.SchemaVersion}'. Expected 1.x.y.",
                document.DocumentId.Value));
        }

        var page = document.PageSettings;
        if (page.WidthPt <= 0 || page.HeightPt <= 0 ||
            page.TopMarginPt < 0 || page.BottomMarginPt < 0 ||
            page.InnerMarginPt < 0 || page.OuterMarginPt < 0 ||
            page.InnerMarginPt + page.OuterMarginPt >= page.WidthPt ||
            page.TopMarginPt + page.BottomMarginPt >= page.HeightPt)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.DocInvalidPageSettings,
                "PageSettings dimensions and margins must be positive and leave non-empty printable area.",
                document.DocumentId.Value));
        }
    }

    private static (HashSet<StyleId> ParagraphIds, HashSet<StyleId> TextIds, HashSet<StyleId> MusicIds) ValidateStyles(
        DocumentStyles styles,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var paragraphIds = new HashSet<StyleId>();
        foreach (var style in styles.ParagraphStyles)
        {
            if (!paragraphIds.Add(style.Id))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.DocDuplicateId,
                    $"Duplicate ParagraphStyleId '{style.Id.Value}'.",
                    style.Id.Value));
            }
        }

        var textIds = new HashSet<StyleId>();
        foreach (var style in styles.TextStyles)
        {
            if (!textIds.Add(style.Id))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.DocDuplicateId,
                    $"Duplicate TextStyleId '{style.Id.Value}'.",
                    style.Id.Value));
            }
        }

        var musicIds = new HashSet<StyleId>();
        foreach (var style in styles.MusicStyles)
        {
            if (!musicIds.Add(style.Id))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.DocDuplicateId,
                    $"Duplicate MusicStyleId '{style.Id.Value}'.",
                    style.Id.Value));
            }

            if (style.LyricsTextStyleId is { } lyricsStyleId && !textIds.Contains(lyricsStyleId))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.RefMissingStyle,
                    $"MusicStyle '{style.Id.Value}' references missing LyricsTextStyleId '{lyricsStyleId.Value}'.",
                    style.Id.Value));
            }
        }

        foreach (var style in styles.ParagraphStyles)
        {
            if (style.DefaultTextStyleId is { } defTextId && !textIds.Contains(defTextId))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.RefMissingStyle,
                    $"ParagraphStyle '{style.Id.Value}' references missing DefaultTextStyleId '{defTextId.Value}'.",
                    style.Id.Value));
            }

            if (style.DefaultMusicStyleId is { } defMusicId && !musicIds.Contains(defMusicId))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.RefMissingStyle,
                    $"ParagraphStyle '{style.Id.Value}' references missing DefaultMusicStyleId '{defMusicId.Value}'.",
                    style.Id.Value));
            }
        }

        if (!paragraphIds.Contains(styles.DefaultParagraphStyleId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.RefMissingStyle,
                $"DefaultParagraphStyleId '{styles.DefaultParagraphStyleId.Value}' does not exist in ParagraphStyles.",
                styles.DefaultParagraphStyleId.Value));
        }

        if (!textIds.Contains(styles.DefaultTextStyleId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.RefMissingStyle,
                $"DefaultTextStyleId '{styles.DefaultTextStyleId.Value}' does not exist in TextStyles.",
                styles.DefaultTextStyleId.Value));
        }

        if (!musicIds.Contains(styles.DefaultMusicStyleId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.RefMissingStyle,
                $"DefaultMusicStyleId '{styles.DefaultMusicStyleId.Value}' does not exist in MusicStyles.",
                styles.DefaultMusicStyleId.Value));
        }

        ValidateStyleInheritance(
            styles.ParagraphStyles,
            static s => s.Id,
            static s => s.BasedOnStyleId,
            paragraphIds,
            "ParagraphStyle",
            diagnostics);

        ValidateStyleInheritance(
            styles.TextStyles,
            static s => s.Id,
            static s => s.BasedOnStyleId,
            textIds,
            "TextStyle",
            diagnostics);

        ValidateStyleInheritance(
            styles.MusicStyles,
            static s => s.Id,
            static s => s.BasedOnStyleId,
            musicIds,
            "MusicStyle",
            diagnostics);

        return (paragraphIds, textIds, musicIds);
    }

    private static void ValidateStyleInheritance<TStyle>(
        ImmutableArray<TStyle> styles,
        Func<TStyle, StyleId> getId,
        Func<TStyle, StyleId?> getBasedOnId,
        HashSet<StyleId> validIds,
        string styleKind,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var parentById = new Dictionary<StyleId, StyleId?>(styles.Length);
        foreach (var style in styles)
        {
            var id = getId(style);
            var parentId = getBasedOnId(style);
            parentById.TryAdd(id, parentId);

            if (parentId is { } targetId && !validIds.Contains(targetId))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.RefMissingStyle,
                    $"{styleKind} '{id.Value}' references missing BasedOnStyleId '{targetId.Value}'.",
                    id.Value));
            }
        }

        foreach (var style in styles)
        {
            var startId = getId(style);
            var visited = new HashSet<StyleId> { startId };
            var current = getBasedOnId(style);
            while (current is { } nextId)
            {
                if (nextId == startId)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.StyleInheritanceCycle,
                        $"{styleKind} '{startId.Value}' participates in an inheritance cycle.",
                        startId.Value));
                    break;
                }

                if (!visited.Add(nextId))
                {
                    break;
                }

                if (!parentById.TryGetValue(nextId, out current))
                {
                    break;
                }
            }
        }
    }

    private static HashSet<MusicSectionId> ValidateMusicSections(
        ImmutableArray<MusicSection> sections,
        HashSet<StyleId> musicStyleIds,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var sectionIds = new HashSet<MusicSectionId>();
        foreach (var section in sections)
        {
            if (!sectionIds.Add(section.Id))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.DocDuplicateId,
                    $"Duplicate MusicSectionId '{section.Id.Value}'.",
                    section.Id.Value));
            }

            if (section.TempoBpm <= 0)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.DocInvalidTempo,
                    $"MusicSection '{section.Id.Value}' TempoBpm must be greater than 0.",
                    section.Id.Value));
            }

            if (section.DefaultMusicStyleId is { } styleId && !musicStyleIds.Contains(styleId))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.RefMissingStyle,
                    $"MusicSection '{section.Id.Value}' references missing MusicStyleId '{styleId.Value}'.",
                    section.Id.Value));
            }
        }

        return sectionIds;
    }

    private static HashSet<AssetId> ValidateAssets(
        ImmutableArray<AssetReference> assets,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var assetIds = new HashSet<AssetId>();
        foreach (var asset in assets)
        {
            if (!assetIds.Add(asset.Id))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.DocDuplicateId,
                    $"Duplicate AssetId '{asset.Id.Value}'.",
                    asset.Id.Value));
            }
        }

        return assetIds;
    }

    private static void ValidateBlocksAndContiguity(
        BookDocument document,
        NotationCatalog catalog,
        HashSet<StyleId> paragraphStyleIds,
        HashSet<StyleId> textStyleIds,
        HashSet<StyleId> musicStyleIds,
        HashSet<MusicSectionId> sectionIds,
        HashSet<AssetId> assetIds,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var blockIds = new HashSet<BlockId>();
        var inlineIds = new HashSet<InlineId>();
        var componentIds = new HashSet<ComponentId>();

        var closedSections = new HashSet<MusicSectionId>();
        MusicSectionId? activeSectionId = null;

        foreach (var block in document.Blocks)
        {
            if (!blockIds.Add(block.Id))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.DocDuplicateId,
                    $"Duplicate BlockId '{block.Id.Value}'.",
                    block.Id.Value));
            }

            switch (block)
            {
                case FlowParagraph paragraph:
                    if (!paragraphStyleIds.Contains(paragraph.ParagraphStyleId))
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.RefMissingStyle,
                            $"FlowParagraph '{paragraph.Id.Value}' references missing ParagraphStyleId '{paragraph.ParagraphStyleId.Value}'.",
                            paragraph.Id.Value));
                    }

                    if (paragraph.HeadingLevel is < 1 or > 6)
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.DocInvalidHeadingLevel,
                            $"FlowParagraph '{paragraph.Id.Value}' HeadingLevel must be between 1 and 6.",
                            paragraph.Id.Value));
                    }

                    foreach (var inline in paragraph.Inlines)
                    {
                        if (!inlineIds.Add(inline.Id))
                        {
                            diagnostics.Add(Diagnostic.Error(
                                DiagnosticCodes.DocDuplicateId,
                                $"Duplicate InlineId '{inline.Id.Value}'.",
                                inline.Id.Value));
                        }

                        ValidateInline(
                            inline,
                            catalog,
                            textStyleIds,
                            musicStyleIds,
                            sectionIds,
                            assetIds,
                            componentIds,
                            closedSections,
                            ref activeSectionId,
                            diagnostics);
                    }

                    break;

                case DecorationBlock decoration:
                    if (!assetIds.Contains(decoration.AssetId))
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.RefMissingAsset,
                            $"DecorationBlock '{decoration.Id.Value}' references missing AssetId '{decoration.AssetId.Value}'.",
                            decoration.Id.Value));
                    }

                    if (decoration.WidthPt <= 0 || decoration.HeightPt <= 0)
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.DocInvalidDimensions,
                            $"DecorationBlock '{decoration.Id.Value}' must have positive dimensions.",
                            decoration.Id.Value));
                    }

                    break;

                case TocBlock toc:
                    if (toc.MaxHeadingLevel is < 1 or > 6)
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.DocInvalidHeadingLevel,
                            $"TocBlock '{toc.Id.Value}' MaxHeadingLevel must be between 1 and 6.",
                            toc.Id.Value));
                    }

                    break;

                case PageBreakBlock:
                case ChapterBreakBlock:
                    break;
            }
        }
    }

    private static void ValidateInline(
        InlineNode inline,
        NotationCatalog catalog,
        HashSet<StyleId> textStyleIds,
        HashSet<StyleId> musicStyleIds,
        HashSet<MusicSectionId> sectionIds,
        HashSet<AssetId> assetIds,
        HashSet<ComponentId> componentIds,
        HashSet<MusicSectionId> closedSections,
        ref MusicSectionId? activeSectionId,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        switch (inline)
        {
            case TextRun textRun:
                if (textRun.Text.Length == 0)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.DocEmptyTextRun,
                        $"TextRun '{textRun.Id.Value}' cannot have empty Text.",
                        textRun.Id.Value));
                }

                if (!textStyleIds.Contains(textRun.TextStyleId))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.RefMissingStyle,
                        $"TextRun '{textRun.Id.Value}' references missing TextStyleId '{textRun.TextStyleId.Value}'.",
                        textRun.Id.Value));
                }

                break;

            case InlineImage image:
                if (!assetIds.Contains(image.AssetId))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.RefMissingAsset,
                        $"InlineImage '{image.Id.Value}' references missing AssetId '{image.AssetId.Value}'.",
                        image.Id.Value));
                }

                if (image.WidthPt <= 0 || image.HeightPt <= 0)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.DocInvalidDimensions,
                        $"InlineImage '{image.Id.Value}' must have positive dimensions.",
                        image.Id.Value));
                }

                break;

            case NeumeCluster cluster:
                TrackMusicSectionContiguity(
                    cluster.Id.Value,
                    cluster.MusicSectionId,
                    sectionIds,
                    closedSections,
                    ref activeSectionId,
                    diagnostics);
                ValidateNeumeCluster(cluster, catalog, textStyleIds, musicStyleIds, componentIds, diagnostics);
                break;

            case MartyriaNode martyria:
                TrackMusicSectionContiguity(
                    martyria.Id.Value,
                    martyria.MusicSectionId,
                    sectionIds,
                    closedSections,
                    ref activeSectionId,
                    diagnostics);
                ValidateMartyriaNode(martyria, catalog, musicStyleIds, diagnostics);
                break;

            case MusicContextNode contextNode:
                TrackMusicSectionContiguity(
                    contextNode.Id.Value,
                    contextNode.MusicSectionId,
                    sectionIds,
                    closedSections,
                    ref activeSectionId,
                    diagnostics);
                ValidateMusicContextNode(contextNode, catalog, diagnostics);
                break;

            case SoftLineBreak:
                break;
        }
    }

    private static void TrackMusicSectionContiguity(
        string sourceId,
        MusicSectionId sectionId,
        HashSet<MusicSectionId> sectionIds,
        HashSet<MusicSectionId> closedSections,
        ref MusicSectionId? activeSectionId,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!sectionIds.Contains(sectionId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.RefMissingMusicSection,
                $"Musical node '{sourceId}' references missing MusicSectionId '{sectionId.Value}'.",
                sourceId));
        }

        if (activeSectionId is null)
        {
            activeSectionId = sectionId;
            return;
        }

        if (activeSectionId.Value == sectionId)
        {
            return;
        }

        if (closedSections.Contains(sectionId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.SecNonContiguousReentry,
                $"Non-contiguous MusicSection order detected: '{sectionId.Value}' reappears after being left (A -> B -> A).",
                sourceId));
        }

        closedSections.Add(activeSectionId.Value);
        activeSectionId = sectionId;
    }

    private static void ValidateNeumeCluster(
        NeumeCluster cluster,
        NotationCatalog catalog,
        HashSet<StyleId> textStyleIds,
        HashSet<StyleId> musicStyleIds,
        HashSet<ComponentId> componentIds,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (cluster.MusicStyleId is { } styleId && !musicStyleIds.Contains(styleId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.RefMissingStyle,
                $"NeumeCluster '{cluster.Id.Value}' references missing MusicStyleId '{styleId.Value}'.",
                cluster.Id.Value));
        }

        if (cluster.Lyrics is { } lyrics)
        {
            if (string.IsNullOrWhiteSpace(lyrics.Text))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.DocWhitespaceLyrics,
                    $"NeumeCluster '{cluster.Id.Value}' Lyrics cannot be empty or whitespace; use null for absent syllables.",
                    cluster.Id.Value));
            }

            if (lyrics.TextStyleId is { } lyricsStyleId && !textStyleIds.Contains(lyricsStyleId))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.RefMissingStyle,
                    $"NeumeCluster '{cluster.Id.Value}' Lyrics references missing TextStyleId '{lyricsStyleId.Value}'.",
                    cluster.Id.Value));
            }
        }

        if (!catalog.TryGetSign(cluster.BaseSignId, out var baseEntry) || baseEntry is null)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatUnknownSignId,
                $"Unknown BaseSignId '{cluster.BaseSignId.Value}' in NeumeCluster '{cluster.Id.Value}'.",
                cluster.Id.Value));
        }
        else if (!baseEntry.Compatibility.CanBeClusterBase || baseEntry.SemanticRole == SemanticRole.MartyriaBase)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatInvalidClusterBase,
                $"Sign '{cluster.BaseSignId.Value}' cannot be used as a NeumeCluster base.",
                cluster.Id.Value));
        }

        var componentCounts = new Dictionary<SignId, int>();
        var presentComponentSignIds = new HashSet<SignId>();

        foreach (var component in cluster.Components)
        {
            if (!componentIds.Add(component.Id))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.DocDuplicateId,
                    $"Duplicate ComponentId '{component.Id.Value}'.",
                    component.Id.Value));
            }

            presentComponentSignIds.Add(component.SignId);
            componentCounts[component.SignId] = componentCounts.GetValueOrDefault(component.SignId) + 1;

            if (!catalog.TryGetSign(component.SignId, out var compEntry) || compEntry is null)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatUnknownSignId,
                    $"Unknown component SignId '{component.SignId.Value}' in NeumeCluster '{cluster.Id.Value}'.",
                    component.Id.Value));
                continue;
            }

            if (!compEntry.Compatibility.CanBeComponent)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatInvalidComponentSign,
                    $"Sign '{component.SignId.Value}' cannot be attached as a component.",
                    component.Id.Value));
            }

            if (compEntry.SemanticRole != component.SemanticRole)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatRoleMismatch,
                    $"Component '{component.SignId.Value}' has role '{component.SemanticRole}', expected '{compEntry.SemanticRole}'.",
                    component.Id.Value));
            }

            if (!compEntry.AllowedAnchorRoles.Contains(component.AnchorRole))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatDisallowedAnchorRole,
                    $"AnchorRole '{component.AnchorRole}' is not allowed for component '{component.SignId.Value}'.",
                    component.Id.Value));
            }

            if (baseEntry is not null &&
                compEntry.Compatibility.RequiredBaseCategories.Length > 0 &&
                !compEntry.Compatibility.RequiredBaseCategories.Contains(baseEntry.Category))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatIncompatibleBaseCategory,
                    $"Component '{component.SignId.Value}' is incompatible with base category '{baseEntry.Category}'.",
                    component.Id.Value));
            }

            if (componentCounts[component.SignId] > compEntry.Compatibility.MaxPerCluster)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatMaxPerClusterExceeded,
                    $"Component '{component.SignId.Value}' exceeds maxPerCluster ({compEntry.Compatibility.MaxPerCluster}).",
                    component.Id.Value));
            }

            if (component.AddedBeats is { } addedBeats && addedBeats < 1)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.ContractInvalidFieldValue,
                    $"Component '{component.SignId.Value}' AddedBeats must be at least 1.",
                    component.Id.Value));
            }
        }

        foreach (var component in cluster.Components)
        {
            if (!catalog.TryGetSign(component.SignId, out var compEntry) || compEntry is null)
            {
                continue;
            }

            foreach (var excluded in compEntry.Compatibility.MutuallyExclusiveWith)
            {
                if (presentComponentSignIds.Contains(excluded))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatMutuallyExclusiveComponents,
                        $"Component '{component.SignId.Value}' cannot coexist with '{excluded.Value}' in the same cluster.",
                        cluster.Id.Value));
                }
            }
        }

        if (cluster.IsonChange is { } ison)
        {
            ValidateIsonChange(ison, catalog, cluster.Id.Value, diagnostics);
        }
    }

    private static void ValidateMartyriaNode(
        MartyriaNode martyria,
        NotationCatalog catalog,
        HashSet<StyleId> musicStyleIds,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!musicStyleIds.Contains(martyria.MusicStyleId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.RefMissingStyle,
                $"MartyriaNode '{martyria.Id.Value}' references missing MusicStyleId '{martyria.MusicStyleId.Value}'.",
                martyria.Id.Value));
        }

        if (!catalog.TryGetSign(martyria.NoteSignId, out var noteEntry) || noteEntry is null)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatUnknownSignId,
                $"Unknown martyria NoteSignId '{martyria.NoteSignId.Value}'.",
                martyria.Id.Value));
        }
        else if (noteEntry.Category != SignCategory.Martyria || noteEntry.SemanticRole != SemanticRole.MartyriaBase)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatInvalidMartyriaSign,
                $"Sign '{martyria.NoteSignId.Value}' is not a valid MartyriaBase sign.",
                martyria.Id.Value));
        }

        if (martyria.ModeSignId is { } modeSignId)
        {
            if (!catalog.TryGetSign(modeSignId, out var modeEntry) || modeEntry is null)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatUnknownSignId,
                    $"Unknown martyria ModeSignId '{modeSignId.Value}'.",
                    martyria.Id.Value));
            }
            else if (modeEntry.Category != SignCategory.Martyria || modeEntry.SemanticRole != SemanticRole.MartyriaComponent)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatInvalidMartyriaSign,
                    $"Sign '{modeSignId.Value}' is not a valid MartyriaComponent sign.",
                    martyria.Id.Value));
            }
        }
    }

    private static void ValidateMusicContextNode(
        MusicContextNode contextNode,
        NotationCatalog catalog,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (contextNode.TempoBpm is <= 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.DocInvalidTempo,
                $"MusicContextNode '{contextNode.Id.Value}' TempoBpm must be greater than 0.",
                contextNode.Id.Value));
        }

        if (contextNode.VisibleSignId is { } visibleSignId && !catalog.ContainsSign(visibleSignId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CatUnknownSignId,
                $"Unknown VisibleSignId '{visibleSignId.Value}' in MusicContextNode '{contextNode.Id.Value}'.",
                contextNode.Id.Value));
        }

        if (contextNode.IsonChange is { } ison)
        {
            ValidateIsonChange(ison, catalog, contextNode.Id.Value, diagnostics);
        }
    }

    private static void ValidateIsonChange(
        IsonChange ison,
        NotationCatalog catalog,
        string sourceId,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (ison.Kind == IsonChangeKind.Set)
        {
            if (ison.Pitch is null)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatInvalidIsonChange,
                    $"IsonChange.Set on '{sourceId}' requires a PitchDescriptor.",
                    sourceId));
            }

            if (ison.SignId is { } signId)
            {
                if (!catalog.TryGetSign(signId, out var entry) || entry is null)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatUnknownSignId,
                        $"Unknown Ison SignId '{signId.Value}'.",
                        sourceId));
                }
                else if (entry.Category != SignCategory.IsonIndicator || signId.Value == "ison.stop")
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatInvalidIsonChange,
                        $"Sign '{signId.Value}' is not valid for IsonChange.Set.",
                        sourceId));
                }
            }
        }
        else if (ison.Kind == IsonChangeKind.Stop)
        {
            if (ison.Pitch is not null)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatInvalidIsonChange,
                    $"IsonChange.Stop on '{sourceId}' must not specify a Pitch.",
                    sourceId));
            }

            if (ison.SignId is { } signId)
            {
                if (!catalog.ContainsSign(signId))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatUnknownSignId,
                        $"Unknown Ison SignId '{signId.Value}'.",
                        sourceId));
                }
                else if (signId.Value != "ison.stop")
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatInvalidIsonChange,
                        $"Sign '{signId.Value}' is not valid for IsonChange.Stop.",
                        sourceId));
                }
            }
        }
    }
}
