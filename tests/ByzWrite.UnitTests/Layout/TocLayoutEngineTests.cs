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
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Layout;

public sealed class TocLayoutEngineTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();
    private static readonly StyleId HeadingStyleId = DocumentStyles.BuiltinHeading1ParagraphStyleId;
    private static readonly StyleId BodyStyleId = DocumentStyles.BuiltinParagraphStyleId;
    private static readonly StyleId BodyTextStyleId = DocumentStyles.BuiltinTextStyleId;

    [Fact]
    public void Toc_generates_entries_from_heading_levels_and_stable_anchors_and_filters_max_level()
    {
        var engine = CreateEngine();
        var tocId = new BlockId("blk_toc");
        var h1Id = new BlockId("blk_h1");
        var h2Id = new BlockId("blk_h2");
        var h3Id = new BlockId("blk_h3");
        var h4Id = new BlockId("blk_h4");

        var blocks = ImmutableArray.Create<DocumentBlock>(
            new TocBlock(tocId, "Contents", maxHeadingLevel: 3, includePageNumbers: true),
            HeadingParagraph(h1Id, 1, "Chapter One"),
            BodyParagraph("blk_b1", "Introductory text"),
            new PageBreakBlock(new BlockId("blk_pb1")),
            HeadingParagraph(h2Id, 2, "Section Two"),
            new PageBreakBlock(new BlockId("blk_pb2")),
            HeadingParagraph(h3Id, 3, "Subsection Three"),
            HeadingParagraph(h4Id, 4, "Excluded Level Four"));

        var doc = CreateDocument("TOC Levels", blocks);
        var res = engine.Layout(DocumentSnapshot.CreateInitial(doc), doc.PageSettings, TestContext.Current.CancellationToken);
        Assert.True(res.IsSuccess, res.IsFailure ? res.Error.Message : string.Empty);

        var layout = res.Value;
        Assert.True(layout.TocConverged);
        Assert.Empty(layout.Diagnostics);
        Assert.Equal(3, layout.TocEntries.Length);

        Assert.Equal([h1Id, h2Id, h3Id], layout.TocEntries.Select(static e => e.TargetBlockId).ToArray());
        Assert.Equal([1, 2, 3], layout.TocEntries.Select(static e => e.HeadingLevel).ToArray());
        Assert.All(layout.TocEntries, entry =>
        {
            var headingAnchor = FindHeadingAnchor(layout, entry.TargetBlockId);
            Assert.NotNull(headingAnchor);
            Assert.Equal(headingAnchor.PageIndex, entry.TargetPageIndex);
            Assert.Equal(headingAnchor.PageIndex + 1, entry.TargetPageNumber);
            Assert.NotNull(entry.PageNumberBoundsPt);
            Assert.True(entry.ReservedNumberColumnWidthPt > 0.0);
            Assert.True(entry.TitleBoundsPt.Right < entry.PageNumberBoundsPt.Value.Left);
        });

        Assert.Contains(layout.Pages[0].Anchors, a => a.Kind == PageAnchorKind.TableOfContents && a.BlockId == tocId);
        Assert.Contains(layout.Pages[0].Lines, l => l.BlockId == tocId && !l.GlyphRuns.IsEmpty);

        // Disable page numbers: reserves 0pt and omits PageNumberBoundsPt.
        var noNumsDoc = doc with
        {
            Blocks = doc.Blocks.SetItem(0, new TocBlock(tocId, "Contents", maxHeadingLevel: 3, includePageNumbers: false)),
        };
        var noNumsRes = engine.Layout(DocumentSnapshot.CreateInitial(noNumsDoc), noNumsDoc.PageSettings, TestContext.Current.CancellationToken);
        Assert.True(noNumsRes.IsSuccess);
        Assert.True(noNumsRes.Value.TocConverged);
        Assert.Equal(3, noNumsRes.Value.TocEntries.Length);
        Assert.All(noNumsRes.Value.TocEntries, e =>
        {
            Assert.Null(e.PageNumberBoundsPt);
            Assert.Equal(0.0, e.ReservedNumberColumnWidthPt);
        });
    }

    [Fact]
    public void Toc_renumbers_after_inserting_content_before_heading_while_preserving_anchors()
    {
        var engine = CreateEngine();
        var tocId = new BlockId("blk_toc");
        var h1Id = new BlockId("blk_h1");
        var h2Id = new BlockId("blk_h2");

        var initialBlocks = ImmutableArray.Create<DocumentBlock>(
            new TocBlock(tocId, "Table of Contents", maxHeadingLevel: 3, includePageNumbers: true),
            HeadingParagraph(h1Id, 1, "First Heading"),
            new PageBreakBlock(new BlockId("blk_pb1")),
            HeadingParagraph(h2Id, 2, "Second Heading"));

        var initialDoc = CreateDocument("Renumber Test", initialBlocks);
        var before = engine.Layout(DocumentSnapshot.CreateInitial(initialDoc), initialDoc.PageSettings, TestContext.Current.CancellationToken).Value;
        Assert.True(before.TocConverged);
        Assert.Equal(1, before.TocEntries.Single(e => e.TargetBlockId == h1Id).TargetPageNumber);
        Assert.Equal(2, before.TocEntries.Single(e => e.TargetBlockId == h2Id).TargetPageNumber);

        // Insert a page break before Second Heading.
        var updatedBlocks = initialBlocks.Insert(2, new PageBreakBlock(new BlockId("blk_pb_extra")));
        var updatedDoc = initialDoc with { Blocks = updatedBlocks };
        var after = engine.Layout(DocumentSnapshot.CreateInitial(updatedDoc), updatedDoc.PageSettings, TestContext.Current.CancellationToken).Value;

        Assert.True(after.TocConverged);
        Assert.Equal(1, after.TocEntries.Single(e => e.TargetBlockId == h1Id).TargetPageNumber);
        Assert.Equal(3, after.TocEntries.Single(e => e.TargetBlockId == h2Id).TargetPageNumber);
        Assert.Equal(h1Id, after.TocEntries[0].TargetBlockId);
        Assert.Equal(h2Id, after.TocEntries[1].TargetBlockId);
    }

    [Fact]
    public void Toc_reserves_number_column_width_and_stabilizes_across_page_digit_growth()
    {
        var engine = CreateEngine();
        var tocId = new BlockId("blk_toc");
        var h1Id = new BlockId("blk_h_last");
        var settings = new PageSettings(
            widthPt: 300.0,
            heightPt: 400.0,
            topMarginPt: 20.0,
            bottomMarginPt: 20.0,
            innerMarginPt: 20.0,
            outerMarginPt: 20.0);

        // Content width is 260pt. FakeTextShaper uses 7pt/char:
        // 2 digits + 12pt gap = 26pt reserved -> titleMax = 234pt (33 chars fit).
        // 3 digits + 12pt gap = 33pt reserved -> titleMax = 227pt (32 chars fit).
        // A 33-char title fits on 1 line with 2 digits and wraps to 2 lines with 3 digits!
        const string boundaryTitle = "AAAA BBBB CCCC DDDD EEEE FFFF GGG";
        Assert.Equal(33, boundaryTitle.Length);

        var blocks99 = BuildBookWithTrailingHeading(tocId, h1Id, boundaryTitle, leadingPageBreaks: 98);
        var doc99 = CreateDocument("99 Pages", blocks99, settings);
        var res99 = engine.Layout(DocumentSnapshot.CreateInitial(doc99), settings, TestContext.Current.CancellationToken);
        Assert.True(res99.IsSuccess);
        var layout99 = res99.Value;
        Assert.True(layout99.TocConverged);
        Assert.Empty(layout99.Diagnostics);
        var entry99 = Assert.Single(layout99.TocEntries);
        Assert.Equal(99, entry99.TargetPageNumber);
        Assert.Equal(26.0, entry99.ReservedNumberColumnWidthPt, 3);

        var blocks100 = BuildBookWithTrailingHeading(tocId, h1Id, boundaryTitle, leadingPageBreaks: 99);
        var doc100 = CreateDocument("100 Pages", blocks100, settings);
        var res100 = engine.Layout(DocumentSnapshot.CreateInitial(doc100), settings, TestContext.Current.CancellationToken);
        Assert.True(res100.IsSuccess);
        var layout100 = res100.Value;
        Assert.True(layout100.TocConverged);
        Assert.True(layout100.TocIterations >= 2);
        Assert.Empty(layout100.Diagnostics);

        var entry100 = Assert.Single(layout100.TocEntries);
        Assert.Equal(100, entry100.TargetPageNumber);
        Assert.Equal(33.0, entry100.ReservedNumberColumnWidthPt, 3);
        Assert.True(entry100.ReservedNumberColumnWidthPt > entry99.ReservedNumberColumnWidthPt);
        Assert.True(entry100.BoundsPt.Height > entry100.PageNumberBoundsPt!.Value.Height);
        Assert.True(entry100.TitleBoundsPt.Right < entry100.PageNumberBoundsPt.Value.Left);

        var headingAnchor = FindHeadingAnchor(layout100, h1Id);
        Assert.NotNull(headingAnchor);
        Assert.Equal(headingAnchor.PageIndex + 1, entry100.TargetPageNumber);
    }

    [Fact]
    public void Toc_multi_page_toc_stabilizes_all_heading_page_numbers()
    {
        var engine = CreateEngine();
        var tocId = new BlockId("blk_toc");
        var settings = new PageSettings(
            widthPt: 400.0,
            heightPt: 180.0,
            topMarginPt: 20.0,
            bottomMarginPt: 20.0,
            innerMarginPt: 20.0,
            outerMarginPt: 20.0);

        var blocks = ImmutableArray.CreateBuilder<DocumentBlock>();
        blocks.Add(new TocBlock(tocId, "Contents", maxHeadingLevel: 2, includePageNumbers: true));
        for (var i = 1; i <= 20; i++)
        {
            blocks.Add(HeadingParagraph(new BlockId($"blk_mh_{i}"), 1, $"Heading {i}"));
            if (i < 20)
            {
                blocks.Add(new PageBreakBlock(new BlockId($"blk_mpb_{i}")));
            }
        }

        var doc = CreateDocument("Multi-page TOC", blocks.ToImmutable(), settings);
        var res = engine.Layout(DocumentSnapshot.CreateInitial(doc), settings, TestContext.Current.CancellationToken);
        Assert.True(res.IsSuccess);

        var layout = res.Value;
        Assert.True(layout.TocConverged);
        Assert.Empty(layout.Diagnostics);
        Assert.Equal(20, layout.TocEntries.Length);

        var tocPages = layout.TocEntries.Select(static e => e.EntryPageIndex).Distinct().Count();
        Assert.True(tocPages >= 2);

        foreach (var entry in layout.TocEntries)
        {
            var anchor = FindHeadingAnchor(layout, entry.TargetBlockId);
            Assert.NotNull(anchor);
            Assert.Equal(anchor.PageIndex + 1, entry.TargetPageNumber);
            Assert.NotNull(entry.PageNumberBoundsPt);
            Assert.True(entry.TitleBoundsPt.Right < entry.PageNumberBoundsPt.Value.Left);
        }
    }

    [Fact]
    public void Toc_forced_nonconvergence_stops_at_iteration_cap_with_finite_diagnostic()
    {
        var tocId = new BlockId("blk_toc");
        var h1Id = new BlockId("blk_h_last");
        var blocks = ImmutableArray.Create<DocumentBlock>(
            new TocBlock(tocId, "Contents", maxHeadingLevel: 3, includePageNumbers: true),
            HeadingParagraph(new BlockId("blk_h_first"), 1, "First"),
            new PageBreakBlock(new BlockId("blk_pb1")),
            HeadingParagraph(h1Id, 1, "Later Heading"));

        var doc = CreateDocument("NonConvergence", blocks);
        var cappedEngine = CreateEngine(maxTocIterations: 1);
        var res = cappedEngine.Layout(DocumentSnapshot.CreateInitial(doc), doc.PageSettings, TestContext.Current.CancellationToken);

        Assert.True(res.IsSuccess);
        var layout = res.Value;
        Assert.False(layout.TocConverged);
        Assert.Equal(1, layout.TocIterations);

        var diag = Assert.Single(layout.Diagnostics, static d => d.Code == DiagnosticCodes.LayoutTocNonConvergence);
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.Equal(tocId.Value, diag.SourceId);
    }

    [Fact]
    public void Toc_enable_disable_and_update_via_EditorSession_round_trips_and_supports_undo_redo()
    {
        var doc = BookDocument.CreateBook("Session TOC");
        var originalParaId = doc.Blocks[0].Id;
        using var session = new EditorSession(doc, Catalog);
        Assert.False(session.HasTableOfContents);

        // Enable TOC preserves caret on the paragraph.
        var enableRes = session.SetTableOfContentsEnabled(true, "Cuprins", maxHeadingLevel: 2, includePageNumbers: true);
        Assert.True(enableRes.IsSuccess);
        Assert.True(session.HasTableOfContents);
        Assert.IsType<TocBlock>(session.CurrentSnapshot.Document.Blocks[0]);
        Assert.Equal(originalParaId, session.Caret.BlockId);

        // No-op enable with identical settings creates no extra Undo entry.
        var revBeforeNoop = session.DocumentRevision;
        var noopRes = session.SetTableOfContentsEnabled(true, "Cuprins", maxHeadingLevel: 2, includePageNumbers: true);
        Assert.True(noopRes.IsSuccess);
        Assert.Null(noopRes.Value);
        Assert.Equal(revBeforeNoop, session.DocumentRevision);

        // Update TOC settings.
        var updateRes = session.UpdateTableOfContents("Index", maxHeadingLevel: 4, includePageNumbers: false);
        Assert.True(updateRes.IsSuccess);
        var toc = session.ActiveTocBlock!;
        Assert.Equal("Index", toc.Title);
        Assert.Equal(4, toc.MaxHeadingLevel);
        Assert.False(toc.IncludePageNumbers);

        // Round-trip through JSON codec.
        var json = BookDocumentJsonCodec.Serialize(session.CurrentSnapshot.Document);
        var parsed = BookDocumentJsonCodec.Deserialize(json);
        Assert.True(parsed.IsSuccess);
        Assert.Equal(session.CurrentSnapshot.Document, parsed.Value);

        // Disable TOC.
        var disableRes = session.SetTableOfContentsEnabled(false);
        Assert.True(disableRes.IsSuccess);
        Assert.False(session.HasTableOfContents);

        // Undo restores TOC, Redo removes it again.
        Assert.True(session.Undo().IsSuccess);
        Assert.True(session.HasTableOfContents);
        Assert.Equal("Index", session.ActiveTocBlock!.Title);
        Assert.True(session.Redo().IsSuccess);
        Assert.False(session.HasTableOfContents);
    }

    private static ImmutableArray<DocumentBlock> BuildBookWithTrailingHeading(
        BlockId tocId,
        BlockId trailingHeadingId,
        string title,
        int leadingPageBreaks)
    {
        var builder = ImmutableArray.CreateBuilder<DocumentBlock>(leadingPageBreaks + 2);
        builder.Add(new TocBlock(tocId, "Contents", maxHeadingLevel: 3, includePageNumbers: true));
        for (var i = 0; i < leadingPageBreaks; i++)
        {
            builder.Add(new PageBreakBlock(new BlockId($"blk_pb_{i}")));
        }

        builder.Add(HeadingParagraph(trailingHeadingId, 1, title));
        return builder.ToImmutable();
    }

    private static FlowParagraph HeadingParagraph(BlockId id, int level, string text)
        => new(
            id,
            HeadingStyleId,
            headingLevel: level,
            keepWithNext: true,
            inlines: [new TextRun(new InlineId($"inl_{id.Value}"), text, BodyTextStyleId)]);

    private static FlowParagraph BodyParagraph(string id, string text)
        => new(
            new BlockId(id),
            BodyStyleId,
            inlines: [new TextRun(new InlineId($"inl_{id}"), text, BodyTextStyleId)]);

    private static PageAnchor? FindHeadingAnchor(LayoutSnapshot layout, BlockId blockId)
    {
        foreach (var page in layout.Pages)
        {
            foreach (var anchor in page.Anchors)
            {
                if (anchor.Kind == PageAnchorKind.Heading && anchor.BlockId == blockId)
                {
                    return anchor;
                }
            }
        }

        return null;
    }

    private static BookDocument CreateDocument(
        string title,
        ImmutableArray<DocumentBlock> blocks,
        PageSettings? pageSettings = null)
        => new(
            BookDocument.CurrentSchemaVersion,
            new DocumentId($"doc_{title.Replace(' ', '_')}"),
            new DocumentMetadata(title: title),
            pageSettings ?? PageSettings.DefaultA4,
            DocumentStyles.CreateBookDefault(),
            [MusicSection.CreateDefault()],
            blocks);

    private static DocumentLayoutEngine CreateEngine(int maxTocIterations = DocumentLayoutEngine.DefaultMaxTocIterations)
    {
        var profile = new NotationFontProfile(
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
            ]);

        var resolver = new FakeFontResolver(profile);
        var shaper = new FakeTextShaper();
        var composer = new ClusterComposer(resolver, new FakeGlyphMetrics(), shaper);
        var lineEngine = new SingleLineLayoutEngine(resolver, shaper, composer);
        return new DocumentLayoutEngine(resolver, lineEngine, maxTocIterations);
    }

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

    private sealed class FakeGlyphMetrics : INotationGlyphMetricsProvider
    {
        public Result<NotationGlyphMetrics, Diagnostic> MeasureGlyph(FontProfileId profileId, GlyphRef glyphRef, double fontSizePt)
            => Result.Ok(new NotationGlyphMetrics((uint)(glyphRef.GlyphId ?? 1), 12.0, new RectPt(0, -23, 12, 4)));
    }

    private sealed class FakeTextShaper : ITextShaper
    {
        public Result<ShapedTextResult, Diagnostic> Shape(string text, ResolvedFontRef font, string? language = null)
        {
            var width = text.Length * 7.0;
            var glyphs = Enumerable.Range(0, text.Length)
                .Select(i => new ShapedGlyph((uint)(100 + i), i, 7.0, 0, 0, new RectPt(i * 7.0, -8, 7.0, 8)))
                .ToImmutableArray();
            var map = Enumerable.Range(0, text.Length).ToImmutableArray();
            return Result.Ok(new ShapedTextResult(glyphs, map, width, new RectPt(0, -8, width, 8)));
        }
    }
}
