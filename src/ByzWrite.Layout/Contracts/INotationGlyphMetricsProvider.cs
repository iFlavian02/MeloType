using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;

namespace ByzWrite.Layout.Contracts;

public readonly record struct NotationGlyphMetrics(
    uint GlyphId,
    double AdvanceXPt,
    RectPt InkBoundsAtOriginPt);

public interface INotationGlyphMetricsProvider
{
    Result<NotationGlyphMetrics, Diagnostic> MeasureGlyph(
        FontProfileId profileId,
        GlyphRef glyphRef,
        double fontSizePt);
}
