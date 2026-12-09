using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Layout.Composition;

/// <summary>
/// Composes a semantic <see cref="NeumeCluster"/> or <see cref="MartyriaNode"/> into
/// deterministic positioned glyphs in typographic points (<c>pt</c>).
/// </summary>
public sealed class ClusterComposer : INotationMetrics
{
    private const string DefaultLyricsFontFamily = "Times New Roman";
    private const double DefaultLyricsFontSizePt = 10.0;
    private const string DefaultLyricsColorHex = "#1F2937";
    private const string DefaultAccentColorHex = "#1D4ED8";

    private readonly IFontResolver _fontResolver;
    private readonly INotationGlyphMetricsProvider _glyphMetrics;
    private readonly ITextShaper _textShaper;

    public ClusterComposer(
        IFontResolver fontResolver,
        INotationGlyphMetricsProvider glyphMetrics,
        ITextShaper textShaper)
    {
        ArgumentNullException.ThrowIfNull(fontResolver);
        ArgumentNullException.ThrowIfNull(glyphMetrics);
        ArgumentNullException.ThrowIfNull(textShaper);

        _fontResolver = fontResolver;
        _glyphMetrics = glyphMetrics;
        _textShaper = textShaper;
    }

    public Result<MeasuredClusterResult, Diagnostic> Measure(
        NeumeCluster cluster,
        MusicStyle musicStyle)
    {
        var composedResult = Compose(cluster, musicStyle);
        if (composedResult.IsFailure)
        {
            return Result.Fail<MeasuredClusterResult>(composedResult.Error);
        }

        var composed = composedResult.Value;
        var glyphs = composed.NotationParts
            .Select(static p => new MeasuredNotationGlyph(
                p.SubFontId,
                p.GlyphId,
                p.PositionPt,
                p.AdvanceXPt,
                p.BoundsPt,
                p.ColorHex))
            .ToImmutableArray();

        return Result.Ok(new MeasuredClusterResult(
            glyphs,
            composed.NeumeBoundsPt,
            composed.CombinedBoundsPt,
            composed.AdvanceWidthPt,
            composed.LeftOverhangPt,
            composed.RightOverhangPt,
            composed.LyricsAnchorPt,
            composed.IsonAnchorPt));
    }

    public Result<ComposedCluster, Diagnostic> Compose(
        NeumeCluster cluster,
        MusicStyle musicStyle,
        TextStyle? lyricsTextStyle = null,
        SignId? previousSignId = null)
    {
        ArgumentNullException.ThrowIfNull(cluster);
        ArgumentNullException.ThrowIfNull(musicStyle);

        var fontSizePt = musicStyle.FontSizePt;
        if (!double.IsFinite(fontSizePt) || fontSizePt <= 0.0)
        {
            return Result.Fail<ComposedCluster>(
                DiagnosticCodes.FontShapingFailed,
                $"MusicStyle '{musicStyle.Name}' has invalid FontSizePt '{fontSizePt}'.");
        }

        var resolvedProfile = _fontResolver.ResolveNotationProfile(cluster.MusicFontProfileId);
        if (resolvedProfile.Profile is null)
        {
            return Result.Fail<ComposedCluster>(
                DiagnosticCodes.FontProfileNotFound,
                $"Notation font profile '{cluster.MusicFontProfileId.Value}' could not be resolved.",
                cluster.Id.Value);
        }

        var profile = resolvedProfile.Profile;
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        diagnostics.AddRange(resolvedProfile.Diagnostics);

        if (!profile.TryGetSign(cluster.BaseSignId, out var baseMapping) || baseMapping is null)
        {
            return Result.Fail<ComposedCluster>(
                DiagnosticCodes.FontSignNotMapped,
                $"Base sign '{cluster.BaseSignId.Value}' is not mapped in profile '{profile.ProfileId.Value}'.",
                cluster.Id.Value);
        }

        var baseMetricsResult = _glyphMetrics.MeasureGlyph(profile.ProfileId, baseMapping.DefaultGlyph, fontSizePt);
        if (baseMetricsResult.IsFailure)
        {
            return Result.Fail<ComposedCluster>(baseMetricsResult.Error);
        }

        var baseMetrics = baseMetricsResult.Value;
        var baseOffset = cluster.VisualOverrides.BaseOffsetEm;
        var baseOriginX = baseOffset.X * fontSizePt;
        var baseOriginY = -baseOffset.Y * fontSizePt;

        var baseAdvancePt = ComputeAdvancePt(baseMapping, baseMapping.AdvancePolicy, baseMetrics.AdvanceXPt, fontSizePt);
        var baseEndX = baseOriginX + baseAdvancePt;
        var cursorX = baseEndX;

        var baseBounds = TranslateRect(baseMetrics.InkBoundsAtOriginPt, baseOriginX, baseOriginY);
        var parts = ImmutableArray.CreateBuilder<ComposedClusterPart>();
        parts.Add(new ComposedClusterPart(
            ClusterPartKind.Base,
            ComponentId: null,
            SignId: cluster.BaseSignId,
            AnchorRole: null,
            SubFontId: baseMapping.DefaultGlyph.SubFontId,
            GlyphId: baseMetrics.GlyphId,
            PositionPt: new PointPt(baseOriginX, baseOriginY),
            AdvanceXPt: baseAdvancePt,
            BoundsPt: baseBounds,
            ColorHex: ResolveColorHex(baseMapping.DefaultColorRole, musicStyle)));

        var neumeBounds = baseBounds;
        var unadjustedCombinedBounds = baseBounds;
        var zeroAdvanceDrift = 0.0;

        var allPresentSignIds = new HashSet<SignId> { cluster.BaseSignId };
        foreach (var comp in cluster.Components)
        {
            allPresentSignIds.Add(comp.SignId);
        }

        SignId? resolvedIsonSignId = null;
        if (cluster.IsonChange is not null)
        {
            resolvedIsonSignId = ResolveIsonSignId(cluster.IsonChange);
            allPresentSignIds.Add(resolvedIsonSignId.Value);
        }

        var overridesByComponentId = BuildComponentOverrideMap(cluster.VisualOverrides.ComponentOverrides);

        foreach (var comp in cluster.Components)
        {
            if (!profile.TryGetSign(comp.SignId, out var compMapping) || compMapping is null)
            {
                return Result.Fail<ComposedCluster>(
                    DiagnosticCodes.FontSignNotMapped,
                    $"Component sign '{comp.SignId.Value}' is not mapped in profile '{profile.ProfileId.Value}'.",
                    cluster.Id.Value);
            }

            var matchedRule = SelectContextualRule(
                compMapping,
                cluster.BaseSignId,
                baseMapping.WidthClass,
                allPresentSignIds,
                previousSignId,
                comp.AnchorRole);

            var glyphRef = matchedRule?.Glyph ?? compMapping.DefaultGlyph;
            var placement = matchedRule?.PlacementMode ?? compMapping.PlacementMode;
            var advPolicy = matchedRule?.AdvancePolicy ?? compMapping.AdvancePolicy;
            var profileOffset = matchedRule?.Offset ?? compMapping.Offset;

            var compMetricsResult = _glyphMetrics.MeasureGlyph(profile.ProfileId, glyphRef, fontSizePt);
            if (compMetricsResult.IsFailure)
            {
                return Result.Fail<ComposedCluster>(compMetricsResult.Error);
            }

            var compMetrics = compMetricsResult.Value;
            var (gx, gy) = ComputePlacementPosition(
                placement,
                baseMapping,
                compMapping,
                comp.AnchorRole,
                baseOriginX,
                baseOriginY,
                baseEndX,
                cursorX,
                baseBounds,
                fontSizePt);

            if (profileOffset is { } off)
            {
                var scale = off.Unit == CoordinateUnit.Em ? fontSizePt : 1.0;
                gx += off.X * scale;
                gy -= off.Y * scale;
            }

            string? colorOverride = null;
            var compOverrideOffsetX = 0.0;
            ComponentVisualOverride? compOverride = null;
            if (overridesByComponentId is not null &&
                overridesByComponentId.TryGetValue(comp.Id, out compOverride))
            {
                compOverrideOffsetX = compOverride.OffsetEm.X;
                gx += compOverride.OffsetEm.X * fontSizePt;
                gy -= compOverride.OffsetEm.Y * fontSizePt;
                colorOverride = compOverride.ColorHexOverride;
            }

            var appliedAdvPt = ComputeAdvancePt(compMapping, advPolicy, compMetrics.AdvanceXPt, fontSizePt);
            if (advPolicy == AdvancePolicy.ZeroAdvance)
            {
                zeroAdvanceDrift += Math.Abs(appliedAdvPt);
            }
            else
            {
                cursorX += appliedAdvPt;
            }

            var compBounds = TranslateRect(compMetrics.InkBoundsAtOriginPt, gx, gy);
            if (HasArea(compBounds))
            {
                neumeBounds = HasArea(neumeBounds) ? UnionRect(neumeBounds, compBounds) : compBounds;
            }

            var unadjustedCompBounds = TranslateRect(compBounds, -(compOverrideOffsetX * fontSizePt), 0.0);
            if (HasArea(unadjustedCompBounds))
            {
                unadjustedCombinedBounds = HasArea(unadjustedCombinedBounds)
                    ? UnionRect(unadjustedCombinedBounds, unadjustedCompBounds)
                    : unadjustedCompBounds;
            }

            if (compOverride is not null &&
                compOverride.OffsetEm != OffsetEm.Zero &&
                HasArea(compBounds) &&
                HasArea(baseBounds) &&
                RectsOverlap(compBounds, baseBounds))
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.LayoutManualOverlap,
                    $"Manual visual override on component '{comp.SignId.Value}' overlaps base sign '{cluster.BaseSignId.Value}'.",
                    comp.Id.Value));
            }

            parts.Add(new ComposedClusterPart(
                ClusterPartKind.Component,
                ComponentId: comp.Id,
                SignId: comp.SignId,
                AnchorRole: comp.AnchorRole,
                SubFontId: glyphRef.SubFontId,
                GlyphId: compMetrics.GlyphId,
                PositionPt: new PointPt(gx, gy),
                AdvanceXPt: appliedAdvPt,
                BoundsPt: compBounds,
                ColorHex: colorOverride ?? ResolveColorHex(compMapping.DefaultColorRole, musicStyle)));
        }

        RectPt? isonBoundsPt = null;
        var isonAnchorPt = new PointPt(baseOriginX + baseAdvancePt * 0.5, -profile.Metrics.IsonBaselineOffsetEm * fontSizePt);

        if (resolvedIsonSignId is { } isonSignId)
        {
            if (!profile.TryGetSign(isonSignId, out var isonMapping) || isonMapping is null)
            {
                return Result.Fail<ComposedCluster>(
                    DiagnosticCodes.FontSignNotMapped,
                    $"Ison sign '{isonSignId.Value}' is not mapped in profile '{profile.ProfileId.Value}'.",
                    cluster.Id.Value);
            }

            var matchedRule = SelectContextualRule(
                isonMapping,
                cluster.BaseSignId,
                baseMapping.WidthClass,
                allPresentSignIds,
                previousSignId,
                AnchorRole.Ison);

            var glyphRef = matchedRule?.Glyph ?? isonMapping.DefaultGlyph;
            var placement = matchedRule?.PlacementMode ?? isonMapping.PlacementMode;
            var advPolicy = matchedRule?.AdvancePolicy ?? isonMapping.AdvancePolicy;
            var profileOffset = matchedRule?.Offset ?? isonMapping.Offset;

            var isonMetricsResult = _glyphMetrics.MeasureGlyph(profile.ProfileId, glyphRef, fontSizePt);
            if (isonMetricsResult.IsFailure)
            {
                return Result.Fail<ComposedCluster>(isonMetricsResult.Error);
            }

            var isonMetrics = isonMetricsResult.Value;
            var (ix, iy) = ComputePlacementPosition(
                placement,
                baseMapping,
                isonMapping,
                AnchorRole.Ison,
                baseOriginX,
                baseOriginY,
                baseEndX,
                cursorX,
                baseBounds,
                fontSizePt);

            iy -= profile.Metrics.IsonBaselineOffsetEm * fontSizePt;

            if (profileOffset is { } off)
            {
                var scale = off.Unit == CoordinateUnit.Em ? fontSizePt : 1.0;
                ix += off.X * scale;
                iy -= off.Y * scale;
            }

            var isonUserOffset = cluster.VisualOverrides.IsonOffsetEm;
            ix += isonUserOffset.X * fontSizePt;
            iy -= isonUserOffset.Y * fontSizePt;

            var isonBounds = TranslateRect(isonMetrics.InkBoundsAtOriginPt, ix, iy);
            if (isonUserOffset == OffsetEm.Zero &&
                HasArea(isonBounds) &&
                HasArea(neumeBounds) &&
                RectsOverlap(isonBounds, neumeBounds))
            {
                var shiftUp = (isonBounds.Bottom - neumeBounds.Top) + (0.08 * fontSizePt);
                iy -= shiftUp;
                isonBounds = TranslateRect(isonMetrics.InkBoundsAtOriginPt, ix, iy);
            }

            var appliedIsonAdvPt = ComputeAdvancePt(isonMapping, advPolicy, isonMetrics.AdvanceXPt, fontSizePt);
            if (advPolicy == AdvancePolicy.ZeroAdvance)
            {
                zeroAdvanceDrift += Math.Abs(appliedIsonAdvPt);
            }
            else
            {
                cursorX += appliedIsonAdvPt;
            }

            isonBoundsPt = isonBounds;
            isonAnchorPt = new PointPt(ix, iy);

            var unadjustedIsonBounds = TranslateRect(isonBounds, -(isonUserOffset.X * fontSizePt), 0.0);
            if (HasArea(unadjustedIsonBounds))
            {
                unadjustedCombinedBounds = HasArea(unadjustedCombinedBounds)
                    ? UnionRect(unadjustedCombinedBounds, unadjustedIsonBounds)
                    : unadjustedIsonBounds;
            }

            if (isonUserOffset != OffsetEm.Zero &&
                HasArea(isonBounds) &&
                HasArea(neumeBounds) &&
                RectsOverlap(isonBounds, neumeBounds))
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.LayoutManualOverlap,
                    $"Manual visual override on ison '{isonSignId.Value}' overlaps neume cluster '{cluster.BaseSignId.Value}'.",
                    cluster.Id.Value));
            }

            parts.Add(new ComposedClusterPart(
                ClusterPartKind.Ison,
                ComponentId: null,
                SignId: isonSignId,
                AnchorRole: AnchorRole.Ison,
                SubFontId: glyphRef.SubFontId,
                GlyphId: isonMetrics.GlyphId,
                PositionPt: new PointPt(ix, iy),
                AdvanceXPt: appliedIsonAdvPt,
                BoundsPt: isonBounds,
                ColorHex: ResolveColorHex(isonMapping.DefaultColorRole, musicStyle)));
        }

        ComposedLyrics? composedLyrics = null;
        RectPt? lyricsBoundsPt = null;
        var defaultLyricsBaselineY = -profile.Metrics.LyricsBaselineOffsetEm * fontSizePt;
        var neumeCenterX = HasArea(neumeBounds)
            ? (neumeBounds.Left + neumeBounds.Right) * 0.5
            : baseOriginX + baseAdvancePt * 0.5;
        var lyricsAnchorPt = new PointPt(neumeCenterX, defaultLyricsBaselineY);

        if (cluster.Lyrics is not null && !string.IsNullOrEmpty(cluster.Lyrics.Text))
        {
            var effectiveFamily = lyricsTextStyle?.FontFamily ?? DefaultLyricsFontFamily;
            var effectiveSize = lyricsTextStyle?.FontSizePt ?? DefaultLyricsFontSizePt;
            var effectiveBold = lyricsTextStyle?.IsBold ?? false;
            var effectiveItalic = lyricsTextStyle?.IsItalic ?? false;
            var effectiveColor = lyricsTextStyle?.ColorHex ?? DefaultLyricsColorHex;
            var language = cluster.Lyrics.Language ?? lyricsTextStyle?.Language;

            var resolvedTextFontResult = _fontResolver.ResolveTextFont(
                effectiveFamily,
                effectiveSize,
                effectiveBold,
                effectiveItalic,
                language);
            if (resolvedTextFontResult.IsFailure)
            {
                return Result.Fail<ComposedCluster>(resolvedTextFontResult.Error);
            }

            var resolvedTextFont = resolvedTextFontResult.Value;
            diagnostics.AddRange(resolvedTextFont.Diagnostics);

            var shapedResult = _textShaper.Shape(cluster.Lyrics.Text, resolvedTextFont.EffectiveFont, language);
            if (shapedResult.IsFailure)
            {
                return Result.Fail<ComposedCluster>(shapedResult.Error);
            }

            var shaped = shapedResult.Value;
            var lyricsUserOffset = cluster.VisualOverrides.LyricsOffsetEm;
            var lyricsBaselineY = defaultLyricsBaselineY;
            var minClearance = Math.Max(2.0, 0.12 * fontSizePt);

            if (lyricsUserOffset == OffsetEm.Zero &&
                HasArea(neumeBounds) &&
                (lyricsBaselineY + shaped.BoundingBoxPt.Top) < neumeBounds.Bottom + minClearance)
            {
                lyricsBaselineY = neumeBounds.Bottom + minClearance - shaped.BoundingBoxPt.Top;
            }

            var lyricsCenterLocalX = (shaped.BoundingBoxPt.Left + shaped.BoundingBoxPt.Right) * 0.5;
            var lyricsOriginX = (neumeCenterX - lyricsCenterLocalX) + (lyricsUserOffset.X * fontSizePt);
            var lyricsOriginY = lyricsBaselineY - (lyricsUserOffset.Y * fontSizePt);

            var lyricsBounds = TranslateRect(shaped.BoundingBoxPt, lyricsOriginX, lyricsOriginY);
            lyricsBoundsPt = lyricsBounds;
            lyricsAnchorPt = new PointPt(neumeCenterX + (lyricsUserOffset.X * fontSizePt), lyricsOriginY);

            var unadjustedLyricsBounds = TranslateRect(lyricsBounds, -(lyricsUserOffset.X * fontSizePt), 0.0);
            if (HasArea(unadjustedLyricsBounds))
            {
                unadjustedCombinedBounds = HasArea(unadjustedCombinedBounds)
                    ? UnionRect(unadjustedCombinedBounds, unadjustedLyricsBounds)
                    : unadjustedLyricsBounds;
            }

            if (lyricsUserOffset != OffsetEm.Zero &&
                HasArea(lyricsBounds) &&
                HasArea(neumeBounds) &&
                RectsOverlap(lyricsBounds, neumeBounds))
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.LayoutManualOverlap,
                    $"Manual visual override on lyrics overlaps neume cluster '{cluster.BaseSignId.Value}'.",
                    cluster.Id.Value));
            }

            composedLyrics = new ComposedLyrics(
                cluster.Lyrics.Text,
                resolvedTextFont.EffectiveFont,
                effectiveColor,
                new PointPt(lyricsOriginX, lyricsOriginY),
                shaped,
                lyricsBounds);
        }

        var combinedBounds = neumeBounds;
        if (isonBoundsPt is { } ib && HasArea(ib))
        {
            combinedBounds = HasArea(combinedBounds) ? UnionRect(combinedBounds, ib) : ib;
        }

        if (lyricsBoundsPt is { } lb && HasArea(lb))
        {
            combinedBounds = HasArea(combinedBounds) ? UnionRect(combinedBounds, lb) : lb;
        }

        var advanceWidthPt = Math.Max(cursorX, 0.0);
        var leftOverhangPt = Math.Max(0.0, -unadjustedCombinedBounds.Left);
        var rightOverhangPt = Math.Max(0.0, unadjustedCombinedBounds.Right - advanceWidthPt);

        return Result.Ok(new ComposedCluster(
            cluster.Id,
            profile.ProfileId,
            profile.ProfileVersion,
            profile.CompositionStrategy,
            parts.ToImmutable(),
            composedLyrics,
            baseBounds,
            neumeBounds,
            isonBoundsPt,
            lyricsBoundsPt,
            combinedBounds,
            baseAdvancePt,
            advanceWidthPt,
            leftOverhangPt,
            rightOverhangPt,
            lyricsAnchorPt,
            isonAnchorPt,
            zeroAdvanceDrift,
            diagnostics.ToImmutable()));
    }

    public Result<ComposedCluster, Diagnostic> ComposeMartyria(
        MartyriaNode node,
        MusicStyle musicStyle)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(musicStyle);

        var components = node.ModeSignId is { } modeSignId
            ? ImmutableArray.Create(new SignComponent(
                new ComponentId($"cmp_{node.Id.Value}_mode"),
                modeSignId,
                SemanticRole.MartyriaComponent,
                AnchorRole.Above))
            : ImmutableArray<SignComponent>.Empty;

        var synthetic = new NeumeCluster(
            node.Id,
            node.MusicSectionId,
            node.NoteSignId,
            components,
            lyrics: null,
            isonChange: null,
            musicFontProfileId: node.MusicFontProfileId,
            musicStyleId: node.MusicStyleId,
            visualOverrides: node.VisualOverrides);

        return Compose(synthetic, musicStyle);
    }

    private static SignId ResolveIsonSignId(IsonChange isonChange)
    {
        if (isonChange.SignId is { } explicitSignId)
        {
            return explicitSignId;
        }

        if (isonChange.Kind == IsonChangeKind.Stop || isonChange.Pitch is null)
        {
            return new SignId("ison.stop");
        }

        return new SignId($"ison.{isonChange.Pitch.StepName.ToLowerInvariant()}");
    }

    private static Dictionary<ComponentId, ComponentVisualOverride>? BuildComponentOverrideMap(
        ImmutableArray<ComponentVisualOverride> overrides)
    {
        if (overrides.IsDefaultOrEmpty)
        {
            return null;
        }

        var map = new Dictionary<ComponentId, ComponentVisualOverride>(overrides.Length);
        foreach (var item in overrides)
        {
            map[item.ComponentId] = item;
        }

        return map;
    }

    private static ContextualVariantRule? SelectContextualRule(
        SignMapping mapping,
        SignId baseSignId,
        WidthClass? baseWidthClass,
        HashSet<SignId> presentSignIds,
        SignId? previousSignId,
        AnchorRole? anchorRole)
    {
        if (mapping.ContextualVariants.IsDefaultOrEmpty)
        {
            return null;
        }

        ContextualVariantRule? best = null;
        foreach (var rule in mapping.ContextualVariants)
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
        SignId baseSignId,
        WidthClass? baseWidthClass,
        HashSet<SignId> presentSignIds,
        SignId? previousSignId,
        AnchorRole? anchorRole)
    {
        if (!when.BaseSignIds.IsDefaultOrEmpty && !when.BaseSignIds.Contains(baseSignId))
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

        if (!when.PreviousSignIds.IsDefaultOrEmpty)
        {
            if (!previousSignId.HasValue || !when.PreviousSignIds.Contains(previousSignId.Value))
            {
                return false;
            }
        }

        if (!when.PresentComponentSignIds.IsDefaultOrEmpty)
        {
            foreach (var required in when.PresentComponentSignIds)
            {
                if (!presentSignIds.Contains(required))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static (double X, double Y) ComputePlacementPosition(
        PlacementMode placement,
        SignMapping baseMapping,
        SignMapping compMapping,
        AnchorRole? anchorRole,
        double baseOriginX,
        double baseOriginY,
        double baseEndX,
        double cursorX,
        RectPt baseBounds,
        double fontSizePt)
    {
        return placement switch
        {
            PlacementMode.Advance => (cursorX, baseOriginY),
            PlacementMode.BackstrikeFromBaseEnd => (baseEndX, baseOriginY),
            PlacementMode.BackstrikeFromBaseOrigin => (baseOriginX, baseOriginY),
            PlacementMode.OpenTypeMark => (baseOriginX, baseOriginY),
            PlacementMode.AnchorToBase => ResolveAnchorPosition(
                baseMapping,
                compMapping,
                anchorRole,
                baseOriginX,
                baseOriginY,
                baseBounds,
                fontSizePt),
            _ => (baseEndX, baseOriginY),
        };
    }

    private static (double X, double Y) ResolveAnchorPosition(
        SignMapping baseMapping,
        SignMapping compMapping,
        AnchorRole? role,
        double baseOriginX,
        double baseBaselineY,
        RectPt baseBounds,
        double fontSizePt)
    {
        double anchorX;
        double anchorY;

        if (role.HasValue && baseMapping.Anchors.TryGetValue(role.Value, out var pt))
        {
            var anchorScale = pt.Unit == CoordinateUnit.Em ? fontSizePt : 1.0;
            anchorX = baseOriginX + (pt.X * anchorScale);
            anchorY = baseBaselineY - (pt.Y * anchorScale);
        }
        else
        {
            (anchorX, anchorY) = ResolveGeometricFallbackAnchor(role, baseOriginX, baseBaselineY, baseBounds, fontSizePt);
        }

        var attachX = 0.0;
        var attachY = 0.0;
        if (compMapping.AttachPoint is { } attach)
        {
            var attachScale = attach.Unit == CoordinateUnit.Em ? fontSizePt : 1.0;
            attachX = attach.X * attachScale;
            attachY = attach.Y * attachScale;
        }

        return (anchorX - attachX, anchorY + attachY);
    }

    private static (double X, double Y) ResolveGeometricFallbackAnchor(
        AnchorRole? role,
        double baseOriginX,
        double baseBaselineY,
        RectPt baseBounds,
        double fontSizePt)
    {
        var centerX = HasArea(baseBounds) ? (baseBounds.Left + baseBounds.Right) * 0.5 : baseOriginX;
        var centerY = HasArea(baseBounds) ? (baseBounds.Top + baseBounds.Bottom) * 0.5 : baseBaselineY;

        return role switch
        {
            AnchorRole.Above => (centerX, (HasArea(baseBounds) ? baseBounds.Top : baseBaselineY) - (0.08 * fontSizePt)),
            AnchorRole.Below => (centerX, (HasArea(baseBounds) ? baseBounds.Bottom : baseBaselineY) + (0.08 * fontSizePt)),
            AnchorRole.Right => ((HasArea(baseBounds) ? baseBounds.Right : baseOriginX) + (0.08 * fontSizePt), centerY),
            AnchorRole.Left => ((HasArea(baseBounds) ? baseBounds.Left : baseOriginX) - (0.08 * fontSizePt), centerY),
            AnchorRole.TopRight => (HasArea(baseBounds) ? baseBounds.Right : baseOriginX, HasArea(baseBounds) ? baseBounds.Top : baseBaselineY),
            AnchorRole.BottomRight => (HasArea(baseBounds) ? baseBounds.Right : baseOriginX, HasArea(baseBounds) ? baseBounds.Bottom : baseBaselineY),
            _ => (centerX, centerY),
        };
    }

    private static double ComputeAdvancePt(
        SignMapping mapping,
        AdvancePolicy policy,
        double fontAdvancePt,
        double fontSizePt)
    {
        return policy switch
        {
            AdvancePolicy.ZeroAdvance => 0.0,
            AdvancePolicy.ExplicitEm => (mapping.ExplicitAdvanceEm ?? 0.0) * fontSizePt,
            AdvancePolicy.UseFontAdvance => fontAdvancePt,
            _ => fontAdvancePt,
        };
    }

    private static string ResolveColorHex(NotationColorRole role, MusicStyle musicStyle)
        => role switch
        {
            NotationColorRole.RubricRed => musicStyle.RubricColorHex,
            NotationColorRole.Accent => DefaultAccentColorHex,
            _ => musicStyle.PrimaryColorHex,
        };

    private static RectPt TranslateRect(RectPt rect, double dx, double dy)
        => new(rect.X + dx, rect.Y + dy, rect.Width, rect.Height);

    private static bool HasArea(RectPt rect)
        => rect.Width > 0.0 || rect.Height > 0.0;

    private static RectPt UnionRect(RectPt a, RectPt b)
    {
        var left = Math.Min(a.Left, b.Left);
        var top = Math.Min(a.Top, b.Top);
        var right = Math.Max(a.Right, b.Right);
        var bottom = Math.Max(a.Bottom, b.Bottom);
        return new RectPt(left, top, right - left, bottom - top);
    }

    private static bool RectsOverlap(RectPt a, RectPt b)
    {
        const double epsilon = 1e-4;
        return a.Left < b.Right - epsilon
            && a.Right > b.Left + epsilon
            && a.Top < b.Bottom - epsilon
            && a.Bottom > b.Top + epsilon;
    }
}
