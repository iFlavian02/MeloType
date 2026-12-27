using System.Collections.Immutable;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class BookStylesAndChaptersTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void Editing_base_heading_style_updates_inherited_headings_with_stable_text_and_ids()
    {
        var doc = BookDocument.CreateBook("Book Inheritance");
        var sec = doc.MusicSections[0];
        var h1Id = new BlockId("blk_h1");
        var h2Id = new BlockId("blk_h2");
        var t1Id = new InlineId("inl_t1");
        var t2Id = new InlineId("inl_t2");

        var seededDoc = doc with
        {
            Blocks =
            [
                new FlowParagraph(h1Id, DocumentStyles.BuiltinHeading1ParagraphStyleId, headingLevel: 1, keepWithNext: true,
                    inlines: [new TextRun(t1Id, "Chapter One Title", DocumentStyles.BuiltinHeading1TextStyleId)]),
                new FlowParagraph(h2Id, DocumentStyles.BuiltinHeading2ParagraphStyleId, headingLevel: 2, keepWithNext: true,
                    inlines: [new TextRun(t2Id, "Section A Title", DocumentStyles.BuiltinHeading2TextStyleId)]),
            ],
        };

        using var session = new EditorSession(seededDoc, Catalog);
        var layoutEngine = CreatePagedLayoutEngine();
        var beforeLayout = layoutEngine.Layout(session.CurrentSnapshot, PageSettings.DefaultA4, TestContext.Current.CancellationToken);
        Assert.True(beforeLayout.IsSuccess);
        Assert.Equal(PageSettings.DefaultA4.InnerMarginPt, beforeLayout.Value.Pages[0].Lines[0].BoundsPt.Left, 2);
        Assert.Equal(PageSettings.DefaultA4.InnerMarginPt, beforeLayout.Value.Pages[0].Lines[1].BoundsPt.Left, 2);

        // Edit base Heading paragraph style alignment -> Center
        var alignRes = session.UpdateParagraphStyleDefinition(
            DocumentStyles.BuiltinHeadingParagraphStyleId,
            alignment: ParagraphAlignment.Center);
        Assert.True(alignRes.IsSuccess);

        // Edit base Heading text style color -> #7A1C1C and italic -> true
        var textRes = session.UpdateTextStyleDefinition(
            DocumentStyles.BuiltinHeadingTextStyleId,
            colorHex: "#7A1C1C",
            isItalic: true);
        Assert.True(textRes.IsSuccess);

        var updatedDoc = session.CurrentSnapshot.Document;

        // Verify inherited resolved paragraph & text styles
        var resolvedH1Para = updatedDoc.Styles.ResolveParagraphStyle(DocumentStyles.BuiltinHeading1ParagraphStyleId)!;
        var resolvedH2Para = updatedDoc.Styles.ResolveParagraphStyle(DocumentStyles.BuiltinHeading2ParagraphStyleId)!;
        Assert.Equal(ParagraphAlignment.Center, resolvedH1Para.Alignment);
        Assert.Equal(ParagraphAlignment.Center, resolvedH2Para.Alignment);

        var resolvedH1Text = updatedDoc.Styles.ResolveTextStyle(DocumentStyles.BuiltinHeading1TextStyleId)!;
        var resolvedH2Text = updatedDoc.Styles.ResolveTextStyle(DocumentStyles.BuiltinHeading2TextStyleId)!;
        Assert.Equal("#7A1C1C", resolvedH1Text.ColorHex);
        Assert.Equal("#7A1C1C", resolvedH2Text.ColorHex);
        Assert.True(resolvedH1Text.IsItalic);
        Assert.True(resolvedH2Text.IsItalic);
        // Distinct overridden sizes preserved
        Assert.Equal(18.0, resolvedH1Text.FontSizePt, 3);
        Assert.Equal(14.0, resolvedH2Text.FontSizePt, 3);

        // Verify stable BlockIds, InlineIds, and text
        var h1After = (FlowParagraph)updatedDoc.Blocks[0];
        var h2After = (FlowParagraph)updatedDoc.Blocks[1];
        Assert.Equal(h1Id, h1After.Id);
        Assert.Equal(h2Id, h2After.Id);
        Assert.Equal(t1Id, h1After.Inlines[0].Id);
        Assert.Equal(t2Id, h2After.Inlines[0].Id);
        Assert.Equal("Chapter One Title", ((TextRun)h1After.Inlines[0]).Text);
        Assert.Equal("Section A Title", ((TextRun)h2After.Inlines[0]).Text);

        // Verify layout geometry & glyph colors reflect inheritance
        var afterLayout = layoutEngine.Layout(session.CurrentSnapshot, PageSettings.DefaultA4, TestContext.Current.CancellationToken);
        Assert.True(afterLayout.IsSuccess);
        var contentCenter = PageSettings.DefaultA4.InnerMarginPt +
            (PageSettings.DefaultA4.WidthPt - PageSettings.DefaultA4.InnerMarginPt - PageSettings.DefaultA4.OuterMarginPt) * 0.5;
        var line0 = afterLayout.Value.Pages[0].Lines[0];
        var line1 = afterLayout.Value.Pages[0].Lines[1];
        Assert.Equal(contentCenter, (line0.BoundsPt.Left + line0.BoundsPt.Right) * 0.5, 1);
        Assert.Equal(contentCenter, (line1.BoundsPt.Left + line1.BoundsPt.Right) * 0.5, 1);
        Assert.Equal("#7A1C1C", line0.GlyphRuns[0].ColorHex);
        Assert.Equal("#7A1C1C", line1.GlyphRuns[0].ColorHex);

        // Undo restores previous style cleanly
        Assert.True(session.Undo().IsSuccess);
        Assert.Equal("#1A1A1A", session.CurrentSnapshot.Document.Styles.ResolveTextStyle(DocumentStyles.BuiltinHeading1TextStyleId)!.ColorHex);
        Assert.True(session.Undo().IsSuccess);
        Assert.Equal(ParagraphAlignment.Left, session.CurrentSnapshot.Document.Styles.ResolveParagraphStyle(DocumentStyles.BuiltinHeading1ParagraphStyleId)!.Alignment);
    }

    [Fact]
    public void DocumentValidator_rejects_missing_parent_and_cyclic_style_inheritance()
    {
        var baseDoc = BookDocument.CreateBook("Cycle Test");
        var missingParentStyles = baseDoc.Styles with
        {
            ParagraphStyles = baseDoc.Styles.ParagraphStyles.Add(
                new ParagraphStyle(
                    new StyleId("para.orphan"),
                    "Orphan",
                    basedOnStyleId: new StyleId("para.does_not_exist"))),
        };
        var missingDiags = DocumentValidator.Validate(baseDoc with { Styles = missingParentStyles }, Catalog);
        Assert.Contains(missingDiags, d => d.Code == DiagnosticCodes.RefMissingStyle && d.SourceId == "para.orphan");

        var aId = new StyleId("text.cycle_a");
        var bId = new StyleId("text.cycle_b");
        var cyclicStyles = baseDoc.Styles with
        {
            TextStyles = baseDoc.Styles.TextStyles
                .Add(new TextStyle(aId, "Cycle A", basedOnStyleId: bId))
                .Add(new TextStyle(bId, "Cycle B", basedOnStyleId: aId)),
        };
        var cycleDiags = DocumentValidator.Validate(baseDoc with { Styles = cyclicStyles }, Catalog);
        Assert.Contains(cycleDiags, d => d.Code == DiagnosticCodes.StyleInheritanceCycle && d.SourceId == "text.cycle_a");
        Assert.Contains(cycleDiags, d => d.Code == DiagnosticCodes.StyleInheritanceCycle && d.SourceId == "text.cycle_b");
    }

    [Fact]
    public void BookDocumentJsonCodec_round_trips_style_inheritance_and_paragraph_alignment()
    {
        var doc = BookDocument.CreateBook("Codec Test");
        var para = (FlowParagraph)doc.Blocks[0];
        var updated = doc with
        {
            Blocks = [para with { Alignment = ParagraphAlignment.Justify }],
        };

        var json = BookDocumentJsonCodec.Serialize(updated);
        var parsed = BookDocumentJsonCodec.Deserialize(json);
        Assert.True(parsed.IsSuccess, parsed.IsFailure ? string.Join("; ", parsed.Error.Select(d => d.Message)) : string.Empty);

        var roundTrippedPara = (FlowParagraph)parsed.Value.Blocks[0];
        Assert.Equal(ParagraphAlignment.Justify, roundTrippedPara.Alignment);

        var h1 = parsed.Value.Styles.FindParagraphStyle(DocumentStyles.BuiltinHeading1ParagraphStyleId);
        Assert.NotNull(h1);
        Assert.Equal(DocumentStyles.BuiltinHeadingParagraphStyleId, h1.BasedOnStyleId);
        Assert.False(h1.OverriddenProperties.HasFlag(ParagraphStyleProperty.Alignment));
    }

    [Fact]
    public void Paragraph_alignment_and_controlled_justification_preserve_logical_positions_on_mixed_rows()
    {
        var lineEngine = CreateLineEngine();
        var sec = MusicSection.CreateDefault(new MusicSectionId("sec_align"), "Chant");
        var t1 = new TextRun(new InlineId("inl_t1"), "Kyrie eleison ", DocumentStyles.BuiltinTextStyleId);
        var c1 = new NeumeCluster(
            new InlineId("inl_c1"),
            sec.Id,
            new SignId("neume.oligon"),
            lyrics: new LyricsAttachment("Κύ", DocumentStyles.BuiltinLyricsTextStyleId, "el"),
            isonChange: IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")));
        var t2 = new TextRun(new InlineId("inl_t2"), " Christe eleison ", DocumentStyles.BuiltinTextStyleId);
        var c2 = new NeumeCluster(
            new InlineId("inl_c2"),
            sec.Id,
            new SignId("neume.petaste"),
            lyrics: new LyricsAttachment("ρι", DocumentStyles.BuiltinLyricsTextStyleId, "el"));
        var t3 = new TextRun(new InlineId("inl_t3"), " Lord have mercy ", DocumentStyles.BuiltinTextStyleId);
        var c3 = new NeumeCluster(new InlineId("inl_c3"), sec.Id, new SignId("neume.oligon"));
        var t4 = new TextRun(new InlineId("inl_t4"), "Amen", DocumentStyles.BuiltinTextStyleId);

        const double maxWidthPt = 175.0;
        var styles = DocumentStyles.CreateBookDefault();

        ParagraphLayoutResult LayoutWith(ParagraphAlignment alignment)
        {
            var para = new FlowParagraph(
                new BlockId("blk_mixed_align"),
                DocumentStyles.BuiltinParagraphStyleId,
                inlines: [t1, c1, t2, c2, t3, c3, t4],
                alignment: alignment);
            var res = lineEngine.LayoutParagraphWrapped(para, styles, maxWidthPt, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(res.IsSuccess);
            return res.Value;
        }

        var left = LayoutWith(ParagraphAlignment.Left);
        var center = LayoutWith(ParagraphAlignment.Center);
        var right = LayoutWith(ParagraphAlignment.Right);
        var justify = LayoutWith(ParagraphAlignment.Justify);

        Assert.True(left.Rows.Length >= 2, $"Expected multiple wrapped rows, got {left.Rows.Length}.");
        Assert.Equal(left.Rows.Length, center.Rows.Length);
        Assert.Equal(left.Rows.Length, right.Rows.Length);
        Assert.Equal(left.Rows.Length, justify.Rows.Length);

        // Logical fragment sequence (BlockId, InlineId, GraphemeStartOffset, GraphemeLength, MusicSectionId) identical across all alignments
        static (BlockId, InlineId, int, int, MusicSectionId?)[] LogicalKeys(ParagraphLayoutResult r)
            => [.. r.Rows.SelectMany(row => row.Fragments.Select(f => (f.BlockId, f.InlineId, f.GraphemeStartOffset, f.GraphemeLength, f.MusicSectionId)))];

        var expectedKeys = LogicalKeys(left);
        Assert.Equal(expectedKeys, LogicalKeys(center));
        Assert.Equal(expectedKeys, LogicalKeys(right));
        Assert.Equal(expectedKeys, LogicalKeys(justify));

        // Center centers row 0 within maxWidthPt
        Assert.True(center.Rows[0].Line.BoundsPt.Left > left.Rows[0].Line.BoundsPt.Left + 0.5);
        // Right pushes row 0 right past Center
        Assert.True(right.Rows[0].Line.BoundsPt.Left > center.Rows[0].Line.BoundsPt.Left + 0.5);
        // Justify keeps row 0 starting at left edge and widens content toward maxWidthPt
        Assert.Equal(0.0, justify.Rows[0].Line.BoundsPt.Left, 2);
        Assert.True(justify.Rows[0].Line.BoundsPt.Right >= left.Rows[0].Line.BoundsPt.Right);
        // Final row remains left-aligned under Justify
        Assert.Equal(left.Rows[^1].Line.BoundsPt.Left, justify.Rows[^1].Line.BoundsPt.Left, 2);
        Assert.Equal(left.Rows[^1].Line.BoundsPt.Right, justify.Rows[^1].Line.BoundsPt.Right, 2);

        // Hit-testing on justified row 0 resolves the cluster accurately
        var justifiedPage = new PageLayout(
            0,
            new SizePt(300, 400),
            [.. justify.Rows.Select(r => r.Line)],
            new RectPt(0, 0, maxWidthPt, 350),
            fragments: [.. justify.Rows.SelectMany(r => r.Fragments)]);
        var clusterFrag = justifiedPage.Fragments.First(f => f.InlineId == c1.Id);
        var caretRect = LineHitTester.ResolveCaretRectPt(justifiedPage, CaretPosition.AfterInline(clusterFrag.BlockId, c1.Id));
        Assert.Equal(clusterFrag.CoreBoundsPt.Right, caretRect.Left, 2);

        // SoftLineBreak row stays left-aligned under Justify
        var softPara = new FlowParagraph(
            new BlockId("blk_soft_justify"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new TextRun(new InlineId("inl_sj1"), "Short line", DocumentStyles.BuiltinTextStyleId),
                new SoftLineBreak(new InlineId("inl_sj_br")),
                new TextRun(new InlineId("inl_sj2"), "Next line", DocumentStyles.BuiltinTextStyleId),
            ],
            alignment: ParagraphAlignment.Justify);
        var softLeft = lineEngine.LayoutParagraphWrapped(
            softPara with { Alignment = ParagraphAlignment.Left },
            styles,
            maxWidthPt: 200.0,
            cancellationToken: TestContext.Current.CancellationToken).Value;
        var softJustify = lineEngine.LayoutParagraphWrapped(
            softPara,
            styles,
            maxWidthPt: 200.0,
            cancellationToken: TestContext.Current.CancellationToken).Value;
        Assert.Equal(softLeft.Rows[0].Line.BoundsPt.Right, softJustify.Rows[0].Line.BoundsPt.Right, 2);

        // Controlled justification caps per-opportunity expansion on sparse non-final rows
        var sparsePara = new FlowParagraph(
            new BlockId("blk_sparse_justify"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new TextRun(new InlineId("inl_sp1"), "A B Supercalifragilisticexpialidociousword", DocumentStyles.BuiltinTextStyleId),
            ],
            alignment: ParagraphAlignment.Justify);
        var sparseLeft = lineEngine.LayoutParagraphWrapped(
            sparsePara with { Alignment = ParagraphAlignment.Left },
            styles,
            maxWidthPt: 180.0,
            cancellationToken: TestContext.Current.CancellationToken).Value;
        var sparseJustify = lineEngine.LayoutParagraphWrapped(
            sparsePara,
            styles,
            maxWidthPt: 180.0,
            cancellationToken: TestContext.Current.CancellationToken).Value;
        Assert.True(sparseJustify.Rows.Length >= 2);
        // Only 1 internal space ("A B") -> expansion is capped at maxExtraPerOpportunity (~18pt), well below slack
        var expansion = sparseJustify.Rows[0].Line.BoundsPt.Right - sparseLeft.Rows[0].Line.BoundsPt.Right;
        Assert.InRange(expansion, 0.1, 18.01);
        Assert.True(sparseJustify.Rows[0].Line.BoundsPt.Right < 180.0);

        // Setting paragraph alignment inside a TextRun applies to the whole paragraph (no per-run alignment)
        var alignDoc = BookDocument.CreateBook("Whole Para Alignment");
        using var alignSession = new EditorSession(alignDoc, Catalog);
        Assert.True(alignSession.InsertNeumeCluster(new SignId("neume.oligon")).IsSuccess);
        Assert.True(alignSession.InsertText("Kyrie").IsSuccess);
        var runInMixed = alignSession.ActiveParagraph!.Inlines.OfType<TextRun>().Single();
        alignSession.MoveCaret(CaretPosition.InText(alignSession.ActiveParagraph.Id, runInMixed.Id, 2));
        Assert.True(alignSession.SetParagraphAlignment(ParagraphAlignment.Right).IsSuccess);
        Assert.Equal(ParagraphAlignment.Right, alignSession.ActiveParagraphAlignment);
        Assert.Equal(ParagraphAlignment.Right, alignSession.ActiveParagraph!.Alignment);
    }

    [Fact]
    public void Chapter_and_page_breaks_preserve_ison_while_StartNewChant_enforces_section_continuity()
    {
        var doc = BookDocument.CreateBook("Chapters and Chants");
        using var session = new EditorSession(doc, Catalog);
        var sec1Id = session.CurrentSnapshot.Document.MusicSections[0].Id;

        // Add cluster with Set Ison Pa in Chant 1
        Assert.True(session.InsertNeumeCluster(new SignId("neume.oligon")).IsSuccess);
        Assert.True(session.SetIsonOnActiveCluster(PitchDescriptor.Pa, new SignId("ison.pa")).IsSuccess);
        Assert.Equal(PitchDescriptor.Pa, session.ActiveIsonStatus.EffectivePitch);

        // Insert PageBreak and ChapterBreak — neither resets ison or creates a new MusicSection
        Assert.True(session.InsertPageBreak().IsSuccess);
        Assert.True(session.InsertChapterBreak("Chapter Two", ChapterPagePolicy.NextPage).IsSuccess);
        Assert.Single(session.CurrentSnapshot.Document.MusicSections);

        // Insert a heading for outline verification
        Assert.True(session.ApplyParagraphStyle(DocumentStyles.BuiltinHeading1ParagraphStyleId).IsSuccess);
        Assert.True(session.InsertText("Troparion Heading").IsSuccess);
        Assert.True(session.InsertParagraphBreak().IsSuccess);

        // Insert another cluster WITHOUT StartNewChant -> stays in Chant 1 and keeps effective ison Pa
        Assert.True(session.InsertNeumeCluster(new SignId("neume.petaste")).IsSuccess);
        var c2 = session.ActiveCluster!;
        Assert.Equal(sec1Id, c2.MusicSectionId);
        Assert.Equal(PitchDescriptor.Pa, session.ActiveIsonStatus.EffectivePitch);

        // Verify outline contains ChapterBreak + Heading 1 in order
        var outline = session.ChapterOutline;
        Assert.Equal(2, outline.Length);
        Assert.Equal(BookOutlineEntryKind.ChapterBreak, outline[0].Kind);
        Assert.Equal("Chapter Two", outline[0].Title);
        Assert.Equal(BookOutlineEntryKind.Heading, outline[1].Kind);
        Assert.Equal(1, outline[1].Level);
        Assert.Equal("Troparion Heading", outline[1].Title);

        // Navigating to outline entry does not modify document revision or undo stack
        var revBeforeNav = session.DocumentRevision;
        Assert.True(session.NavigateToBlock(outline[1].BlockId));
        Assert.Equal(revBeforeNav, session.DocumentRevision);

        // Move to end and explicitly StartNewChant with initial ison Di
        session.MoveCaretToDocumentEnd();
        var chantRes = session.StartNewChant(
            "Chant Two",
            initialPitch: PitchDescriptor.Di,
            isonPolicy: new IsonPolicy(true, PitchDescriptor.Di, false));
        Assert.True(chantRes.IsSuccess);
        Assert.Equal(2, session.CurrentSnapshot.Document.MusicSections.Length);
        var sec2Id = session.CurrentSnapshot.Document.MusicSections[1].Id;
        Assert.NotEqual(sec1Id, sec2Id);

        Assert.True(session.InsertNeumeCluster(new SignId("neume.oligon")).IsSuccess);
        var c3 = session.ActiveCluster!;
        Assert.Equal(sec2Id, c3.MusicSectionId);
        Assert.Equal(PitchDescriptor.Di, session.ActiveIsonStatus.EffectivePitch);

        // Section continuity guard: attempting to append a sec1 cluster after sec2 fails atomically
        var revBeforeBad = session.DocumentRevision;
        var lastPara = session.CurrentSnapshot.Document.Blocks.OfType<FlowParagraph>().Last();
        var badCluster = new NeumeCluster(InlineId.New(), sec1Id, new SignId("neume.oligon"));
        var badTx = new EditTransaction(
            "Invalid reentry",
            [new InsertInlineOperation(lastPara.Id, lastPara.Inlines.Length, badCluster)],
            session.Selection);
        var badRes = DocumentReducer.Apply(session.CurrentSnapshot, badTx, Catalog);
        Assert.True(badRes.IsFailure);
        Assert.Equal(DiagnosticCodes.SecNonContiguousReentry, badRes.Error.Code);
        Assert.Equal(revBeforeBad, session.DocumentRevision);

        // Mid-section StartNewChant between two Chant 1 clusters also fails atomically with SEC_NON_CONTIGUOUS_REENTRY
        var firstPara = session.CurrentSnapshot.Document.Blocks.OfType<FlowParagraph>().First();
        var firstCluster = firstPara.Inlines.OfType<NeumeCluster>().First();
        session.MoveCaret(CaretPosition.AfterInline(firstPara.Id, firstCluster.Id));
        var revBeforeMidChant = session.DocumentRevision;
        var midChantRes = session.StartNewChant("Illegal Middle Chant");
        Assert.True(midChantRes.IsFailure);
        Assert.Equal(DiagnosticCodes.SecNonContiguousReentry, midChantRes.Error.Code);
        Assert.Equal(revBeforeMidChant, session.DocumentRevision);
        Assert.Equal(2, session.CurrentSnapshot.Document.MusicSections.Length);
    }

    private static SingleLineLayoutEngine CreateLineEngine()
    {
        var profile = BuildTestProfile();
        var resolver = new FakeFontResolver(profile);
        var shaper = new FakeTextShaper();
        var composer = new ClusterComposer(resolver, new FakeGlyphMetrics(), shaper);
        return new SingleLineLayoutEngine(resolver, shaper, composer);
    }

    private static DocumentLayoutEngine CreatePagedLayoutEngine()
    {
        var profile = BuildTestProfile();
        var resolver = new FakeFontResolver(profile);
        var shaper = new FakeTextShaper();
        var composer = new ClusterComposer(resolver, new FakeGlyphMetrics(), shaper);
        var lineEngine = new SingleLineLayoutEngine(resolver, shaper, composer);
        return new DocumentLayoutEngine(resolver, lineEngine);
    }

    private static NotationFontProfile BuildTestProfile()
        => new(
            "1.0.0",
            FontProfileId.DefaultEzPsaltica,
            "1.0.0",
            "Test",
            CompositionStrategy.GeometricAnchors,
            new LicensingMetadata("Test", false, false, false),
            [new SubFontDescriptor("sub", "Test.ttf", "Test", SubFontRole.PrimaryNotation, 2048, CmapMode.SymbolPua)],
            new ProfileMetrics(22.0, 0.25, -0.35, 0.0),
            [
                new SignMapping(new SignId("neume.oligon"), new GlyphRef("sub", glyphId: 49), PlacementMode.Advance),
                new SignMapping(new SignId("neume.petaste"), new GlyphRef("sub", glyphId: 50), PlacementMode.Advance),
                new SignMapping(new SignId("ison.pa"), new GlyphRef("sub", glyphId: 99), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
            ]);

    private sealed class FakeFontResolver(NotationFontProfile profile) : IFontResolver
    {
        public ImmutableArray<Diagnostic> LoadDiagnostics => ImmutableArray<Diagnostic>.Empty;

        public ImmutableArray<NotationFontPickerEntry> GetAvailableMusicFontProfiles()
            => [new NotationFontPickerEntry(profile.ProfileId, profile.DisplayName, profile.ProfileVersion, profile.CompositionStrategy, true)];

        public Result<NotationFontPickerEntry, Diagnostic> ValidateMusicFontCandidate(string candidateIdOrFamilyName)
            => Result.Ok(GetAvailableMusicFontProfiles()[0]);

        public ResolvedNotationProfile ResolveNotationProfile(FontProfileId profileId)
            => new(profileId, profile, false, NotationFallbackMode.None, profile.CompositionStrategy);

        public Result<ResolvedTextFont, Diagnostic> ResolveTextFont(
            string fontFamily,
            double fontSizePt,
            bool isBold = false,
            bool isItalic = false,
            string? language = null)
        {
            var effective = new ResolvedFontRef(fontFamily, fontSizePt, isBold, isItalic, FontVersion: "1.0");
            var identity = new FontIdentity(fontFamily, "1.0", new string('a', 64), null, 2048, 1600, -400, false, false);
            return Result.Ok(new ResolvedTextFont(fontFamily, effective, identity, false));
        }
    }

    private sealed class FakeTextShaper : ITextShaper
    {
        public Result<ShapedTextResult, Diagnostic> Shape(string text, ResolvedFontRef font, string? language = null)
        {
            var glyphs = ImmutableArray.CreateBuilder<ShapedGlyph>(text.Length);
            var map = ImmutableArray.CreateBuilder<int>(text.Length);
            var x = 0.0;
            var charWidth = font.FontSizePt * 0.5;
            for (var i = 0; i < text.Length; i++)
            {
                var advance = text[i] == ' ' ? charWidth * 0.6 : charWidth;
                glyphs.Add(new ShapedGlyph((uint)text[i], i, advance, 0.0, 0.0, new RectPt(x, -font.FontSizePt * 0.8, advance, font.FontSizePt)));
                map.Add(i);
                x += advance;
            }

            return Result.Ok(new ShapedTextResult(
                glyphs.MoveToImmutable(),
                map.MoveToImmutable(),
                x,
                new RectPt(0.0, -font.FontSizePt * 0.8, x, font.FontSizePt)));
        }
    }

    private sealed class FakeGlyphMetrics : INotationGlyphMetricsProvider
    {
        public Result<NotationGlyphMetrics, Diagnostic> MeasureGlyph(FontProfileId profileId, GlyphRef glyphRef, double fontSizePt)
            => Result.Ok(new NotationGlyphMetrics(
                (uint)(glyphRef.GlyphId ?? 1),
                fontSizePt * 0.6,
                new RectPt(0.0, -fontSizePt * 0.6, fontSizePt * 0.6, fontSizePt * 0.7)));
    }
}
