using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Text;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Fonts;

public sealed class HarfBuzzTextShaperTests
{
    private static NotationCatalog LoadProductionCatalog()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "notation", "catalog-v1.json");
        var json = File.ReadAllText(path);
        var result = NotationCatalogLoader.LoadFromJson(json);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    [Fact]
    public void Romanian_diacritics_shape_with_zero_notdef_and_exact_grapheme_mapping()
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);

        const string text = "Doamne, miluiește-ne pe noi — ăâîșțĂÂÎȘȚ";
        var fontResult = resolver.ResolveTextFont("Times New Roman", 12.0, language: "ro");
        Assert.True(fontResult.IsSuccess);

        var shapedResult = shaper.Shape(text, fontResult.Value.EffectiveFont, language: "ro");
        Assert.True(shapedResult.IsSuccess, shapedResult.IsFailure ? shapedResult.Error.Message : string.Empty);

        var shaped = shapedResult.Value;
        Assert.True(shaped.TotalAdvancePt > 0.0);
        Assert.Equal(GraphemeHelper.GetGraphemeLength(text), shaped.GraphemeToFirstGlyphIndex.Length);
        Assert.All(shaped.Glyphs, static g => Assert.NotEqual(0u, g.GlyphId));

        var prevGrapheme = -1;
        foreach (var glyph in shaped.Glyphs)
        {
            Assert.True(glyph.GraphemeClusterIndex >= prevGrapheme);
            prevGrapheme = glyph.GraphemeClusterIndex;
        }
    }

    [Fact]
    public void Polytonic_greek_precomposed_and_decomposed_shape_with_zero_notdef()
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);
        var font = resolver.ResolveTextFont("Times New Roman", 14.0, language: "el").Value.EffectiveFont;

        const string precomposed = "Κύριε ἐλέησον, ψυχῶν ἡμῶν, ἅγιος";
        var preResult = shaper.Shape(precomposed, font, language: "el");
        Assert.True(preResult.IsSuccess);
        Assert.Equal(GraphemeHelper.GetGraphemeLength(precomposed), preResult.Value.GraphemeToFirstGlyphIndex.Length);
        Assert.All(preResult.Value.Glyphs, static g => Assert.NotEqual(0u, g.GlyphId));

        // Decomposed base + combining marks: α + U+0313 + U+0301 + U+0345, and Κυ\u0301ριε
        const string decomposed = "α\u0313\u0301\u0345 Κυ\u0301ριε";
        var decResult = shaper.Shape(decomposed, font, language: "el");
        Assert.True(decResult.IsSuccess);
        Assert.Equal(GraphemeHelper.GetGraphemeLength(decomposed), decResult.Value.GraphemeToFirstGlyphIndex.Length);
        Assert.All(decResult.Value.Glyphs, static g => Assert.NotEqual(0u, g.GlyphId));

        var (firstStart, firstCount) = ShapedTextMetrics.GetGlyphRangeForGrapheme(decResult.Value, 0);
        Assert.Equal(0, firstStart);
        Assert.True(firstCount >= 1);
        for (var i = 0; i < firstCount; i++)
        {
            Assert.Equal(0, decResult.Value.Glyphs[firstStart + i].GraphemeClusterIndex);
        }
    }

    [Fact]
    public void EC02_deleting_composed_character_decrements_grapheme_count_without_orphan_combining_marks()
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);
        var font = resolver.ResolveTextFont("Times New Roman", 12.0, language: "el").Value.EffectiveFont;
        var catalog = LoadProductionCatalog();

        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var run = new TextRun(new InlineId("inl_ec02_shape"), "α\u0313\u0301ω", DocumentStyles.BuiltinTextStyleId);
        var snap = DocumentSnapshot.CreateInitial(doc with { Blocks = [para with { Inlines = [run] }] });

        var beforeShaped = shaper.Shape(run.Text, font, language: "el").Value;
        Assert.Equal(2, beforeShaped.GraphemeToFirstGlyphIndex.Length);

        var caret = CaretPosition.InText(para.Id, run.Id, 1);
        var editResult = DocumentReducer.Apply(
            snap,
            new EditTransaction("EC02 Backspace", [new DeleteBackwardOperation(caret)], DocumentSelection.Collapsed(caret)),
            catalog);

        Assert.True(editResult.IsSuccess);
        var updatedRun = (TextRun)((FlowParagraph)editResult.Value.Snapshot.Document.Blocks[0]).Inlines[0];
        Assert.Equal("ω", updatedRun.Text);

        var afterShaped = shaper.Shape(updatedRun.Text, font, language: "el").Value;
        Assert.Single(afterShaped.GraphemeToFirstGlyphIndex);
        Assert.True(afterShaped.TotalAdvancePt < beforeShaped.TotalAdvancePt);
        Assert.All(afterShaped.Glyphs, static g => Assert.Equal(0, g.GraphemeClusterIndex));
    }

    [Fact]
    public void Shaping_metrics_are_deterministic_across_cache_clear_and_new_instances()
    {
        using var resolver1 = new DefaultFontResolver();
        using var resolver2 = new DefaultFontResolver();
        var shaper1 = new HarfBuzzTextShaper(resolver1);
        var shaper2 = new HarfBuzzTextShaper(resolver2);

        const string text = "Κύριε ἐλέησον — ăâîșț";
        var font1 = resolver1.ResolveTextFont("Times New Roman", 13.5, language: "el").Value.EffectiveFont;
        var font2 = resolver2.ResolveTextFont("Times New Roman", 13.5, language: "el").Value.EffectiveFont;

        var first = shaper1.Shape(text, font1, language: "el").Value;
        var cached = shaper1.Shape(text, font1, language: "el").Value;
        shaper1.ClearCache();
        var afterClear = shaper1.Shape(text, font1, language: "el").Value;
        var otherInstance = shaper2.Shape(text, font2, language: "el").Value;

        AssertShapedEqual(first, cached);
        AssertShapedEqual(first, afterClear);
        AssertShapedEqual(first, otherInstance);
    }

    [Fact]
    public void Bounded_lru_cache_evicts_least_recently_used_entry()
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver, new TextShaperOptions { MaxCacheEntries = 3 });
        var font = resolver.ResolveTextFont("Times New Roman", 12.0).Value.EffectiveFont;

        shaper.Shape("A", font); // miss -> [A]
        shaper.Shape("B", font); // miss -> [B, A]
        shaper.Shape("C", font); // miss -> [C, B, A]
        shaper.Shape("A", font); // hit  -> [A, C, B]
        shaper.Shape("D", font); // miss -> evicts B -> [D, A, C]

        var statsAfterEvict = shaper.GetCacheStatistics();
        Assert.Equal(3, statsAfterEvict.Count);
        Assert.Equal(3, statsAfterEvict.Capacity);
        Assert.Equal(1, statsAfterEvict.Hits);
        Assert.Equal(4, statsAfterEvict.Misses);
        Assert.Equal(1, statsAfterEvict.Evictions);

        shaper.Shape("A", font); // should still hit
        var statsAfterA = shaper.GetCacheStatistics();
        Assert.Equal(2, statsAfterA.Hits);

        shaper.Shape("B", font); // should miss (was evicted)
        var statsAfterB = shaper.GetCacheStatistics();
        Assert.Equal(5, statsAfterB.Misses);
        Assert.Equal(2, statsAfterB.Evictions);
    }

    [Fact]
    public void Measurement_and_skia_drawing_use_the_exact_same_effective_font()
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);

        var resolvedText = resolver.ResolveTextFont("MissingFont_For_Draw_Test", 16.0, language: "ro").Value;
        Assert.True(resolvedText.IsFallback);

        var shaped = shaper.Shape("Doamne Κύριε", resolvedText.EffectiveFont, language: "ro").Value;
        var handle = resolver.ResolveLoadedFont(resolvedText.EffectiveFont).Value;

        Assert.Equal(resolvedText.Identity.FamilyName, handle.SkTypeface.FamilyName);
        Assert.Equal(resolvedText.Identity.Sha256Hex, handle.Identity.Sha256Hex);

        var glyphIds = new ushort[shaped.Glyphs.Length];
        var positions = new SKPoint[shaped.Glyphs.Length];
        var penX = 8f;
        const float baselineY = 32f;

        for (var i = 0; i < shaped.Glyphs.Length; i++)
        {
            var g = shaped.Glyphs[i];
            glyphIds[i] = (ushort)g.GlyphId;
            positions[i] = new SKPoint(penX + (float)g.OffsetXPt, baselineY + (float)g.OffsetYPt);
            penX += (float)g.AdvanceXPt;
        }

        using var skFont = new SKFont(handle.SkTypeface, (float)resolvedText.EffectiveFont.FontSizePt);
        using var blobBuilder = new SKTextBlobBuilder();
        blobBuilder.AddPositionedRun(glyphIds, skFont, positions);
        using var blob = blobBuilder.Build();
        Assert.NotNull(blob);

        using var bitmap = new SKBitmap(256, 64);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        canvas.DrawText(blob, 0f, 0f, paint);

        var hasInk = false;
        for (var y = 0; y < bitmap.Height && !hasInk; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y) != SKColors.White)
                {
                    hasInk = true;
                    break;
                }
            }
        }

        Assert.True(hasInk);
    }

    [Fact]
    public void Composition_root_resolves_ITextShaper()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var shaper = provider.GetRequiredService<ITextShaper>();
        var resolver = provider.GetRequiredService<IFontResolver>();

        var font = resolver.ResolveTextFont("Times New Roman", 12.0).Value.EffectiveFont;
        var result = shaper.Shape("Test", font);
        Assert.True(result.IsSuccess);
    }

    private static void AssertShapedEqual(ShapedTextResult expected, ShapedTextResult actual)
    {
        Assert.Equal(expected.TotalAdvancePt, actual.TotalAdvancePt);
        Assert.Equal(expected.BoundingBoxPt, actual.BoundingBoxPt);
        Assert.Equal(expected.GraphemeToFirstGlyphIndex.AsEnumerable(), actual.GraphemeToFirstGlyphIndex.AsEnumerable());
        Assert.Equal(expected.Glyphs.Length, actual.Glyphs.Length);

        for (var i = 0; i < expected.Glyphs.Length; i++)
        {
            Assert.Equal(expected.Glyphs[i], actual.Glyphs[i]);
        }
    }
}
