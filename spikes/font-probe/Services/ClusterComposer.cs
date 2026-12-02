using System.Collections.Immutable;
using ByzWrite.Spikes.FontProbe.Models;
using SkiaSharp;

namespace ByzWrite.Spikes.FontProbe.Services;

public sealed record ComponentSpec(
    string SignId,
    AnchorRole? AnchorRole = null);

public sealed record ProbeClusterSpec(
    string Id,
    string Label,
    string BaseSignId,
    ImmutableArray<ComponentSpec> Components,
    string? Lyrics = null,
    string? IsonSignId = null,
    string? PreviousSignId = null);

public sealed record ComposedCluster(
    string ClusterId,
    ImmutableArray<PositionedGlyphRun> Runs,
    SKRect NeumeBoundsPt,
    SKRect TotalBoundsPt,
    float CursorAdvancePt,
    float ZeroAdvanceBackstrikeDriftPt,
    int NotdefCount);

public static class ClusterComposer
{
    private static readonly SKColor PrimaryInkColor = new(0x18, 0x18, 0x1B);
    private static readonly SKColor RubricRedColor = new(0xB9, 0x1C, 0x1C);
    private static readonly SKColor AccentColor = new(0x1D, 0x4E, 0xD8);
    private static readonly SKColor LyricsColor = new(0x1F, 0x29, 0x37);

    public static ComposedCluster Compose(
        ProbeClusterSpec spec,
        NotationFontProfile profile,
        FontRegistry fonts,
        float originXPt,
        float notationBaselineYPt,
        float notationFontSizePt,
        float lyricsFontSizePt)
    {
        if (!profile.Signs.TryGetValue(spec.BaseSignId, out SignMapping? baseMapping))
        {
            throw new KeyNotFoundException($"BaseSignId '{spec.BaseSignId}' not found in profile '{profile.ProfileId}'.");
        }

        var runs = ImmutableArray.CreateBuilder<PositionedGlyphRun>();
        int totalNotdef = 0;
        float zeroAdvanceDrift = 0f;

        LoadedFont baseFont = fonts.GetFont(baseMapping.DefaultGlyph.SubFontId);
        uint baseGid = fonts.ResolveNotationGlyphId(baseMapping.DefaultGlyph.SubFontId, baseMapping.DefaultGlyph);
        float baseAdvancePt = ComputeAdvancePt(baseMapping, baseMapping.AdvancePolicy, baseFont, baseGid, notationFontSizePt);

        float baseOriginX = originXPt;
        float baseEndX = baseOriginX + baseAdvancePt;
        float cursorX = baseEndX;

        SKRect baseBounds = baseFont.GetGlyphBoundsPt(baseGid, baseOriginX, notationBaselineYPt, notationFontSizePt);
        runs.Add(new PositionedGlyphRun(
            "notation",
            baseMapping.DefaultGlyph.SubFontId,
            baseFont.SkTypeface,
            notationFontSizePt,
            ResolveColor(baseMapping.DefaultColorRole),
            ImmutableArray.Create((ushort)baseGid),
            ImmutableArray.Create(new SKPoint(baseOriginX, notationBaselineYPt)),
            baseBounds,
            baseGid == 0 ? 1 : 0));

        SKRect neumeBounds = baseBounds;

        var allPresentSignIds = new HashSet<string>(StringComparer.Ordinal) { spec.BaseSignId };
        foreach (ComponentSpec c in spec.Components)
        {
            allPresentSignIds.Add(c.SignId);
        }
        if (spec.IsonSignId is not null)
        {
            allPresentSignIds.Add(spec.IsonSignId);
        }

        var componentQueue = new List<ComponentSpec>(spec.Components);
        if (spec.IsonSignId is not null)
        {
            componentQueue.Add(new ComponentSpec(spec.IsonSignId, AnchorRole.Ison));
        }

        foreach (ComponentSpec comp in componentQueue)
        {
            if (!profile.Signs.TryGetValue(comp.SignId, out SignMapping? compMapping))
            {
                throw new KeyNotFoundException($"Component SignId '{comp.SignId}' not found in profile.");
            }

            ContextualVariantRule? matchedRule = SelectContextualRule(
                compMapping,
                spec.BaseSignId,
                baseMapping.WidthClass,
                allPresentSignIds,
                spec.PreviousSignId,
                comp.AnchorRole);

            GlyphRef glyphRef = matchedRule?.Glyph ?? compMapping.DefaultGlyph;
            PlacementMode placement = matchedRule?.PlacementMode ?? compMapping.PlacementMode;
            AdvancePolicy advPolicy = matchedRule?.AdvancePolicy ?? compMapping.AdvancePolicy;
            CoordinatePoint? offset = matchedRule?.Offset ?? compMapping.Offset;

            LoadedFont compFont = fonts.GetFont(glyphRef.SubFontId);
            uint compGid = fonts.ResolveNotationGlyphId(glyphRef.SubFontId, glyphRef);

            float gx = placement switch
            {
                PlacementMode.Advance => cursorX,
                PlacementMode.BackstrikeFromBaseEnd => baseEndX,
                PlacementMode.BackstrikeFromBaseOrigin => baseOriginX,
                PlacementMode.AnchorToBase => ResolveAnchorX(baseMapping, compMapping, comp.AnchorRole, baseOriginX, notationFontSizePt),
                _ => baseEndX
            };

            float gy = notationBaselineYPt;
            if (placement == PlacementMode.AnchorToBase)
            {
                gy = ResolveAnchorY(baseMapping, compMapping, comp.AnchorRole, notationBaselineYPt, notationFontSizePt);
            }

            if (offset is not null)
            {
                float scale = offset.Unit == CoordinateUnit.Em ? notationFontSizePt : 1f;
                gx += offset.X * scale;
                gy -= offset.Y * scale;
            }

            float appliedAdvPt = ComputeAdvancePt(compMapping, advPolicy, compFont, compGid, notationFontSizePt);
            if (advPolicy == AdvancePolicy.ZeroAdvance)
            {
                zeroAdvanceDrift += Math.Abs(appliedAdvPt);
            }
            else
            {
                cursorX += appliedAdvPt;
            }

            SKRect compBounds = compFont.GetGlyphBoundsPt(compGid, gx, gy, notationFontSizePt);
            if (!compBounds.IsEmpty)
            {
                neumeBounds = neumeBounds.IsEmpty ? compBounds : SKRect.Union(neumeBounds, compBounds);
            }

            runs.Add(new PositionedGlyphRun(
                "notation",
                glyphRef.SubFontId,
                compFont.SkTypeface,
                notationFontSizePt,
                ResolveColor(compMapping.DefaultColorRole),
                ImmutableArray.Create((ushort)compGid),
                ImmutableArray.Create(new SKPoint(gx, gy)),
                compBounds,
                compGid == 0 ? 1 : 0));
        }

        SKRect totalBounds = neumeBounds;

        if (!string.IsNullOrEmpty(spec.Lyrics))
        {
            float lyricsBaselineY = notationBaselineYPt - profile.Metrics.LyricsBaselineOffsetEm * notationFontSizePt;
            ShapedTextResult probe = TextShaper.ShapeText(
                fonts.TextFont,
                spec.Lyrics,
                "lyrics",
                0f,
                lyricsBaselineY,
                lyricsFontSizePt,
                LyricsColor);

            float neumeCenterX = (neumeBounds.Left + neumeBounds.Right) * 0.5f;
            float lyricsCenterX = (probe.Run.BoundsPt.Left + probe.Run.BoundsPt.Right) * 0.5f;
            float shiftX = neumeCenterX - lyricsCenterX;

            ShapedTextResult centered = TextShaper.ShapeText(
                fonts.TextFont,
                spec.Lyrics,
                "lyrics",
                shiftX,
                lyricsBaselineY,
                lyricsFontSizePt,
                LyricsColor);

            runs.Add(centered.Run);
            totalNotdef += centered.Run.NotdefCount;
            totalBounds = totalBounds.IsEmpty ? centered.Run.BoundsPt : SKRect.Union(totalBounds, centered.Run.BoundsPt);
        }

        return new ComposedCluster(
            spec.Id,
            runs.ToImmutable(),
            neumeBounds,
            totalBounds,
            cursorX - originXPt,
            zeroAdvanceDrift,
            totalNotdef);
    }

    private static ContextualVariantRule? SelectContextualRule(
        SignMapping mapping,
        string baseSignId,
        WidthClass? baseWidthClass,
        HashSet<string> presentSignIds,
        string? previousSignId,
        AnchorRole? anchorRole)
    {
        if (mapping.ContextualVariants is not { IsDefaultOrEmpty: false } variants)
        {
            return null;
        }

        ContextualVariantRule? best = null;
        foreach (ContextualVariantRule rule in variants)
        {
            if (!MatchesCondition(rule.When, baseSignId, baseWidthClass, presentSignIds, previousSignId, anchorRole))
            {
                continue;
            }

            if (best is null || rule.Priority > best.Priority)
            {
                best = rule;
            }
        }

        return best;
    }

    private static bool MatchesCondition(
        ContextualCondition when,
        string baseSignId,
        WidthClass? baseWidthClass,
        HashSet<string> presentSignIds,
        string? previousSignId,
        AnchorRole? anchorRole)
    {
        if (when.BaseSignIds is { IsDefaultOrEmpty: false } baseIds && !baseIds.Contains(baseSignId))
        {
            return false;
        }

        if (when.BaseWidthClass.HasValue && when.BaseWidthClass.Value != baseWidthClass)
        {
            return false;
        }

        if (when.AnchorRole.HasValue && when.AnchorRole.Value != anchorRole)
        {
            return false;
        }

        if (when.PreviousSignIds is { IsDefaultOrEmpty: false } prevIds)
        {
            if (previousSignId is null || !prevIds.Contains(previousSignId))
            {
                return false;
            }
        }

        if (when.PresentComponentSignIds is { IsDefaultOrEmpty: false } requiredPresent)
        {
            foreach (string req in requiredPresent)
            {
                if (!presentSignIds.Contains(req))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static float ComputeAdvancePt(
        SignMapping mapping,
        AdvancePolicy policy,
        LoadedFont font,
        uint glyphId,
        float fontSizePt)
    {
        return policy switch
        {
            AdvancePolicy.ZeroAdvance => 0f,
            AdvancePolicy.ExplicitEm => (mapping.ExplicitAdvanceEm ?? 0f) * fontSizePt,
            AdvancePolicy.UseFontAdvance => font.GetHorizontalAdvancePt(glyphId, fontSizePt),
            _ => font.GetHorizontalAdvancePt(glyphId, fontSizePt)
        };
    }

    private static float ResolveAnchorX(
        SignMapping baseMapping,
        SignMapping compMapping,
        AnchorRole? role,
        float baseOriginX,
        float fontSizePt)
    {
        float anchorX = 0f;
        if (role.HasValue && baseMapping.Anchors is not null && baseMapping.Anchors.TryGetValue(role.Value, out CoordinatePoint? pt))
        {
            anchorX = pt.X * (pt.Unit == CoordinateUnit.Em ? fontSizePt : 1f);
        }

        float attachX = compMapping.AttachPoint is not null
            ? compMapping.AttachPoint.X * (compMapping.AttachPoint.Unit == CoordinateUnit.Em ? fontSizePt : 1f)
            : 0f;

        return baseOriginX + anchorX - attachX;
    }

    private static float ResolveAnchorY(
        SignMapping baseMapping,
        SignMapping compMapping,
        AnchorRole? role,
        float baseBaselineY,
        float fontSizePt)
    {
        float anchorY = 0f;
        if (role.HasValue && baseMapping.Anchors is not null && baseMapping.Anchors.TryGetValue(role.Value, out CoordinatePoint? pt))
        {
            anchorY = pt.Y * (pt.Unit == CoordinateUnit.Em ? fontSizePt : 1f);
        }

        float attachY = compMapping.AttachPoint is not null
            ? compMapping.AttachPoint.Y * (compMapping.AttachPoint.Unit == CoordinateUnit.Em ? fontSizePt : 1f)
            : 0f;

        return baseBaselineY - (anchorY - attachY);
    }

    private static SKColor ResolveColor(ColorRole role) => role switch
    {
        ColorRole.RubricRed => RubricRedColor,
        ColorRole.Accent => AccentColor,
        _ => PrimaryInkColor
    };
}
