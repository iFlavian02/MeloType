using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Infrastructure.Fonts;

/// <summary>
/// Resolves notation glyph IDs, horizontal advances, and Y-down ink bounding boxes
/// from <see cref="ILoadedFontProvider"/> via HarfBuzzSharp.
/// </summary>
public sealed class HarfBuzzNotationGlyphMetricsProvider : INotationGlyphMetricsProvider
{
    private readonly ILoadedFontProvider _fontProvider;

    public HarfBuzzNotationGlyphMetricsProvider(ILoadedFontProvider fontProvider)
    {
        ArgumentNullException.ThrowIfNull(fontProvider);
        _fontProvider = fontProvider;
    }

    public Result<NotationGlyphMetrics, Diagnostic> MeasureGlyph(
        FontProfileId profileId,
        GlyphRef glyphRef,
        double fontSizePt)
    {
        ArgumentNullException.ThrowIfNull(glyphRef);

        if (!double.IsFinite(fontSizePt) || fontSizePt <= 0.0)
        {
            return Result.Fail<NotationGlyphMetrics>(
                DiagnosticCodes.FontShapingFailed,
                $"FontSizePt '{fontSizePt}' must be a finite positive number.");
        }

        var handleResult = _fontProvider.ResolveLoadedSubFont(profileId, glyphRef.SubFontId);
        if (handleResult.IsFailure)
        {
            return Result.Fail<NotationGlyphMetrics>(handleResult.Error);
        }

        var handle = handleResult.Value;
        if (!handle.TryResolveNotationGlyphId(glyphRef, out var gid) || gid == 0)
        {
            return Result.Fail<NotationGlyphMetrics>(
                DiagnosticCodes.FontGlyphMissing,
                $"Notation glyph could not be resolved in sub-font '{glyphRef.SubFontId}' (charCode={glyphRef.CharCode}, glyphId={glyphRef.GlyphId}).",
                glyphRef.SubFontId);
        }

        lock (handle.SyncLock)
        {
            ObjectDisposedException.ThrowIf(handle.IsDisposed, handle);
            var scale = (fontSizePt * handle.ScaleFactor) / handle.Identity.UnitsPerEm;
            var advanceXPt = handle.HbFont.GetHorizontalGlyphAdvance(gid) * scale;

            RectPt inkBounds;
            if (handle.HbFont.TryGetGlyphExtents(gid, out var ext) &&
                (ext.Width != 0 || ext.Height != 0))
            {
                var x1 = ext.XBearing * scale;
                var x2 = (ext.XBearing + ext.Width) * scale;
                var y1 = -ext.YBearing * scale;
                var y2 = -(ext.YBearing + ext.Height) * scale;

                inkBounds = new RectPt(
                    Math.Min(x1, x2),
                    Math.Min(y1, y2),
                    Math.Abs(x2 - x1),
                    Math.Abs(y2 - y1));
            }
            else
            {
                inkBounds = new RectPt(0.0, 0.0, 0.0, 0.0);
            }

            return Result.Ok(new NotationGlyphMetrics(gid, advanceXPt, inkBounds));
        }
    }
}
