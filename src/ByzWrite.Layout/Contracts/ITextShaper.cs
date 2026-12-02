using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Layout.Contracts;

public sealed record ResolvedFontRef(
    string FontFamily,
    double FontSizePt,
    bool IsBold = false,
    bool IsItalic = false,
    string? SubFontId = null,
    string? FontVersion = null);

public sealed record ShapedGlyph(
    uint GlyphId,
    int GraphemeClusterIndex,
    double AdvanceXPt,
    double OffsetXPt,
    double OffsetYPt,
    RectPt BoundsPt);

public sealed record ShapedTextResult
{
    public ShapedTextResult(
        ImmutableArray<ShapedGlyph> glyphs,
        ImmutableArray<int> graphemeToFirstGlyphIndex,
        double totalAdvancePt,
        RectPt boundingBoxPt)
    {
        Glyphs = glyphs.IsDefault ? ImmutableArray<ShapedGlyph>.Empty : glyphs;
        GraphemeToFirstGlyphIndex = graphemeToFirstGlyphIndex.IsDefault
            ? ImmutableArray<int>.Empty
            : graphemeToFirstGlyphIndex;
        TotalAdvancePt = totalAdvancePt;
        BoundingBoxPt = boundingBoxPt;
    }

    public ImmutableArray<ShapedGlyph> Glyphs { get; init; }

    public ImmutableArray<int> GraphemeToFirstGlyphIndex { get; init; }

    public double TotalAdvancePt { get; init; }

    public RectPt BoundingBoxPt { get; init; }
}

public interface ITextShaper
{
    Result<ShapedTextResult, Diagnostic> Shape(
        string text,
        ResolvedFontRef font,
        string? language = null);
}
