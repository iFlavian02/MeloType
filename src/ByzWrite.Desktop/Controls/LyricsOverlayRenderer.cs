using System.Globalization;
using Avalonia;
using Avalonia.Media;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Resources;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;

namespace ByzWrite.Desktop.Controls;

/// <summary>
/// Geometry and rendering helper for the anchored Lyrics Mode syllable editing field
/// and end-of-section indicator on <see cref="EditorSurfaceControl"/>.
/// </summary>
internal static class LyricsOverlayRenderer
{
    private static readonly Typeface LyricsTypeface = new("Times New Roman", FontStyle.Normal, FontWeight.Normal);
    private static readonly Typeface BadgeTypeface = new("Segoe UI", FontStyle.Normal, FontWeight.SemiBold);

    private static readonly IBrush FieldBackground = new SolidColorBrush(Color.FromRgb(245, 243, 255));
    private static readonly IPen FieldBorderPen = new Pen(new SolidColorBrush(Color.FromRgb(124, 58, 237)), 1.5);
    private static readonly IBrush SelectionBrush = new SolidColorBrush(Color.FromArgb(80, 124, 58, 237));
    private static readonly IBrush PreeditBackground = new SolidColorBrush(Color.FromRgb(237, 233, 254));
    private static readonly IPen PreeditUnderlinePen = new Pen(new SolidColorBrush(Color.FromRgb(109, 40, 217)), 1.25);
    private static readonly IBrush TextBrush = new SolidColorBrush(Color.FromRgb(31, 41, 55));
    private static readonly IBrush PreeditTextBrush = new SolidColorBrush(Color.FromRgb(109, 40, 217));
    private static readonly IBrush CaretBrush = new SolidColorBrush(Color.FromRgb(109, 40, 217));
    private static readonly IBrush EndBadgeBackground = new SolidColorBrush(Color.FromRgb(254, 243, 199));
    private static readonly IPen EndBadgeBorderPen = new Pen(new SolidColorBrush(Color.FromRgb(217, 119, 6)), 1.0);
    private static readonly IBrush EndBadgeTextBrush = new SolidColorBrush(Color.FromRgb(146, 64, 14));
    private static readonly IBrush HintBadgeBackground = new SolidColorBrush(Color.FromRgb(241, 245, 249));
    private static readonly IPen HintBadgeBorderPen = new Pen(new SolidColorBrush(Color.FromRgb(148, 163, 184)), 1.0);
    private static readonly IBrush HintBadgeTextBrush = new SolidColorBrush(Color.FromRgb(71, 85, 105));

    public static Rect? ComputeFieldRectDip(
        SingleLineLayoutResult? layout,
        EditorSession? session,
        double zoomFactor,
        double paddingPt)
    {
        if (layout is null || session is null || !session.LyricsState.HasTargetCluster || session.LyricsState.ClusterId is not { } clusterId)
        {
            return null;
        }

        var rectPt = LyricsAnchorResolver.ResolveLyricsFieldRectPt(layout, clusterId);
        if (rectPt is null)
        {
            return null;
        }

        var originOffset = new PointPt(
            paddingPt - layout.Line.BoundsPt.Left,
            paddingPt - layout.Line.BoundsPt.Top);

        var topLeftDip = ViewportCoordinateTransform.PointPtToDip(
            new PointPt(rectPt.Value.Left, rectPt.Value.Top),
            zoomFactor,
            originOffset);
        var bottomRightDip = ViewportCoordinateTransform.PointPtToDip(
            new PointPt(rectPt.Value.Right, rectPt.Value.Bottom),
            zoomFactor,
            originOffset);

        var baseWidthDip = Math.Max(48.0 * zoomFactor, bottomRightDip.X - topLeftDip.X);
        var baseHeightDip = Math.Max(22.0 * zoomFactor, bottomRightDip.Y - topLeftDip.Y);
        var centerXDip = (topLeftDip.X + bottomRightDip.X) * 0.5;

        var displayText = BuildDisplayText(session, out _, out _);
        var fontSizeDip = GetFontSizeDip(zoomFactor);
        var padXDip = GetHorizontalPaddingDip(zoomFactor);
        var measuredTextWidth = MeasureWidth(displayText, fontSizeDip);

        var finalWidthDip = Math.Max(baseWidthDip, measuredTextWidth + (padXDip * 2.0) + 6.0);
        var finalLeftDip = Math.Max(2.0, centerXDip - (finalWidthDip * 0.5));

        return new Rect(finalLeftDip, topLeftDip.Y, finalWidthDip, baseHeightDip);
    }

    public static Rect? ComputePagedFieldRectDip(
        LayoutSnapshot? layout,
        PageViewportIndex viewportIndex,
        double surfaceWidthDip,
        EditorSession? session,
        double zoomFactor)
    {
        if (layout is null || session is null || !session.LyricsState.HasTargetCluster || session.LyricsState.ClusterId is not { } clusterId)
        {
            return null;
        }

        var resolved = LyricsAnchorResolver.ResolveLyricsFieldRectPt(layout, clusterId);
        if (resolved is null)
        {
            return null;
        }

        var (pageIndex, rectPt) = resolved.Value;
        if ((uint)pageIndex >= (uint)viewportIndex.PageCount)
        {
            return null;
        }

        var mapped = viewportIndex.PageRectPtToDip(pageIndex, rectPt, zoomFactor, surfaceWidthDip);
        return FinalizeFieldRectDip(new Rect(mapped.X, mapped.Y, mapped.Width, mapped.Height), session, zoomFactor);
    }

    private static Rect FinalizeFieldRectDip(Rect rawRectDip, EditorSession session, double zoomFactor)
    {
        var baseWidthDip = Math.Max(48.0 * zoomFactor, rawRectDip.Width);
        var baseHeightDip = Math.Max(22.0 * zoomFactor, rawRectDip.Height);
        var centerXDip = rawRectDip.X + (rawRectDip.Width * 0.5);

        var displayText = BuildDisplayText(session, out _, out _);
        var fontSizeDip = GetFontSizeDip(zoomFactor);
        var padXDip = GetHorizontalPaddingDip(zoomFactor);
        var measuredTextWidth = MeasureWidth(displayText, fontSizeDip);

        var finalWidthDip = Math.Max(baseWidthDip, measuredTextWidth + (padXDip * 2.0) + 6.0);
        var finalLeftDip = Math.Max(2.0, centerXDip - (finalWidthDip * 0.5));

        return new Rect(finalLeftDip, rawRectDip.Y, finalWidthDip, baseHeightDip);
    }

    public static Rect ComputeCaretRectDip(
        Rect fieldRectDip,
        EditorSession session,
        double zoomFactor)
    {
        var fontSizeDip = GetFontSizeDip(zoomFactor);
        var padXDip = GetHorizontalPaddingDip(zoomFactor);

        var displayText = BuildDisplayText(session, out var preeditStartUtf16, out var preeditLengthUtf16);
        var caretUtf16 = GraphemeHelper.GraphemeToUtf16Index(
            session.LyricsState.DraftText,
            session.LyricsState.CaretGraphemeOffset);

        var effectiveCaretUtf16 = caretUtf16;
        if (preeditLengthUtf16 > 0)
        {
            var preeditCursor = Math.Clamp(session.PreeditCursorOffset ?? preeditLengthUtf16, 0, preeditLengthUtf16);
            effectiveCaretUtf16 = preeditStartUtf16 + preeditCursor;
        }

        var fullWidth = MeasureWidth(displayText, fontSizeDip);
        var textOriginX = ComputeTextOriginX(fieldRectDip, fullWidth, padXDip);
        var prefixWidth = effectiveCaretUtf16 > 0
            ? MeasureWidth(displayText[..Math.Min(effectiveCaretUtf16, displayText.Length)], fontSizeDip)
            : 0.0;

        var caretX = Math.Clamp(textOriginX + prefixWidth, fieldRectDip.Left + 3.0, fieldRectDip.Right - 3.0);
        var caretWidth = Math.Max(1.5, 1.5 * zoomFactor);
        var verticalInset = Math.Max(3.0, 3.0 * zoomFactor);

        return new Rect(
            caretX,
            fieldRectDip.Top + verticalInset,
            caretWidth,
            Math.Max(10.0, fieldRectDip.Height - (verticalInset * 2.0)));
    }

    public static void Render(
        DrawingContext context,
        SingleLineLayoutResult? layout,
        EditorSession session,
        double zoomFactor,
        double paddingPt)
    {
        if (!session.LyricsState.IsActive)
        {
            return;
        }

        if (session.LyricsState.NeedsClusterSelection)
        {
            RenderPromptBadge(context, zoomFactor, paddingPt);
            return;
        }

        var fieldRect = ComputeFieldRectDip(layout, session, zoomFactor, paddingPt);
        if (fieldRect is null)
        {
            return;
        }

        RenderField(context, fieldRect.Value, session, zoomFactor);
    }

    public static void RenderPaged(
        DrawingContext context,
        LayoutSnapshot? layout,
        PageViewportIndex viewportIndex,
        double surfaceWidthDip,
        EditorSession session,
        double zoomFactor,
        double paddingPt)
    {
        if (!session.LyricsState.IsActive)
        {
            return;
        }

        if (session.LyricsState.NeedsClusterSelection)
        {
            RenderPromptBadge(context, zoomFactor, paddingPt);
            return;
        }

        var fieldRect = ComputePagedFieldRectDip(layout, viewportIndex, surfaceWidthDip, session, zoomFactor);
        if (fieldRect is null)
        {
            return;
        }

        RenderField(context, fieldRect.Value, session, zoomFactor);
    }

    private static void RenderField(
        DrawingContext context,
        Rect rect,
        EditorSession session,
        double zoomFactor)
    {
        context.DrawRectangle(FieldBackground, FieldBorderPen, rect, 4.0, 4.0);

        var fontSizeDip = GetFontSizeDip(zoomFactor);
        var padXDip = GetHorizontalPaddingDip(zoomFactor);
        var displayText = BuildDisplayText(session, out var preeditStartUtf16, out var preeditLengthUtf16);
        var formatted = CreateFormattedText(displayText, fontSizeDip, TextBrush);
        var textOriginX = ComputeTextOriginX(rect, formatted.Width, padXDip);
        var textOriginY = rect.Top + Math.Max(1.0, (rect.Height - formatted.Height) * 0.5);

        if (session.LyricsState.HasSelection && preeditLengthUtf16 == 0)
        {
            var draft = session.LyricsState.DraftText;
            var selStartUtf16 = GraphemeHelper.GraphemeToUtf16Index(draft, session.LyricsState.SelectionStartGrapheme);
            var selEndUtf16 = GraphemeHelper.GraphemeToUtf16Index(draft, session.LyricsState.SelectionEndGrapheme);
            var startX = textOriginX + MeasureWidth(draft[..selStartUtf16], fontSizeDip);
            var endX = textOriginX + MeasureWidth(draft[..selEndUtf16], fontSizeDip);
            var selRect = new Rect(
                startX,
                rect.Top + 2.0,
                Math.Max(2.0, endX - startX),
                Math.Max(8.0, rect.Height - 4.0));
            context.FillRectangle(SelectionBrush, selRect);
        }

        if (preeditLengthUtf16 > 0)
        {
            var beforePreedit = displayText[..preeditStartUtf16];
            var preeditSlice = displayText.Substring(preeditStartUtf16, preeditLengthUtf16);
            var afterPreedit = displayText[(preeditStartUtf16 + preeditLengthUtf16)..];

            var beforeWidth = MeasureWidth(beforePreedit, fontSizeDip);
            var preeditFormatted = CreateFormattedText(preeditSlice, fontSizeDip, PreeditTextBrush);
            var preeditRect = new Rect(
                textOriginX + beforeWidth - 1.0,
                rect.Top + 2.0,
                Math.Max(6.0, preeditFormatted.Width + 2.0),
                Math.Max(8.0, rect.Height - 4.0));
            context.FillRectangle(PreeditBackground, preeditRect);

            if (beforePreedit.Length > 0)
            {
                context.DrawText(CreateFormattedText(beforePreedit, fontSizeDip, TextBrush), new Point(textOriginX, textOriginY));
            }

            context.DrawText(preeditFormatted, new Point(textOriginX + beforeWidth, textOriginY));
            context.DrawLine(
                PreeditUnderlinePen,
                new Point(textOriginX + beforeWidth, textOriginY + preeditFormatted.Height),
                new Point(textOriginX + beforeWidth + preeditFormatted.Width, textOriginY + preeditFormatted.Height));

            if (afterPreedit.Length > 0)
            {
                context.DrawText(
                    CreateFormattedText(afterPreedit, fontSizeDip, TextBrush),
                    new Point(textOriginX + beforeWidth + preeditFormatted.Width, textOriginY));
            }
        }
        else if (displayText.Length > 0)
        {
            context.DrawText(formatted, new Point(textOriginX, textOriginY));
        }

        var caretRect = ComputeCaretRectDip(rect, session, zoomFactor);
        context.FillRectangle(CaretBrush, caretRect);

        if (session.IsEndOfSectionIndicatorVisible)
        {
            RenderEndOfSectionBadge(context, rect, zoomFactor);
        }
    }

    private static void RenderEndOfSectionBadge(DrawingContext context, Rect fieldRect, double zoomFactor)
    {
        var badgeFontSize = Math.Max(10.0, 9.5 * zoomFactor);
        var label = new FormattedText(
            UiStrings.LyricsEndOfSectionLabel,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            BadgeTypeface,
            badgeFontSize,
            EndBadgeTextBrush);

        var padX = 6.0;
        var padY = 2.0;
        var badgeWidth = label.Width + (padX * 2.0);
        var badgeHeight = label.Height + (padY * 2.0);
        var badgeLeft = Math.Max(2.0, fieldRect.Left + ((fieldRect.Width - badgeWidth) * 0.5));
        var badgeTop = fieldRect.Bottom + 4.0;
        var badgeRect = new Rect(badgeLeft, badgeTop, badgeWidth, badgeHeight);

        context.DrawRectangle(EndBadgeBackground, EndBadgeBorderPen, badgeRect, 3.0, 3.0);
        context.DrawText(label, new Point(badgeRect.Left + padX, badgeRect.Top + padY));
    }

    private static void RenderPromptBadge(DrawingContext context, double zoomFactor, double paddingPt)
    {
        var scale = ViewportCoordinateTransform.DipPerPt * zoomFactor;
        var label = new FormattedText(
            UiStrings.LyricsSelectNeumeHint,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            BadgeTypeface,
            Math.Max(11.0, 10.0 * zoomFactor),
            HintBadgeTextBrush);

        var x = Math.Max(4.0, paddingPt * scale);
        var y = Math.Max(4.0, (paddingPt + 24.0) * scale);
        var rect = new Rect(x, y, label.Width + 14.0, label.Height + 8.0);
        context.DrawRectangle(HintBadgeBackground, HintBadgeBorderPen, rect, 4.0, 4.0);
        context.DrawText(label, new Point(rect.Left + 7.0, rect.Top + 4.0));
    }

    private static string BuildDisplayText(
        EditorSession session,
        out int preeditStartUtf16,
        out int preeditLengthUtf16)
    {
        var draft = session.LyricsState.DraftText;
        if (!session.IsComposing)
        {
            preeditStartUtf16 = 0;
            preeditLengthUtf16 = 0;
            return draft;
        }

        var startGrapheme = session.LyricsState.SelectionStartGrapheme;
        var endGrapheme = session.LyricsState.SelectionEndGrapheme;
        var startUtf16 = GraphemeHelper.GraphemeToUtf16Index(draft, startGrapheme);
        var endUtf16 = GraphemeHelper.GraphemeToUtf16Index(draft, endGrapheme);

        preeditStartUtf16 = startUtf16;
        preeditLengthUtf16 = session.PreeditText.Length;
        return string.Concat(draft.AsSpan(0, startUtf16), session.PreeditText, draft.AsSpan(endUtf16));
    }

    private static double ComputeTextOriginX(Rect fieldRect, double textWidth, double padXDip)
    {
        var centered = fieldRect.Left + ((fieldRect.Width - textWidth) * 0.5);
        return Math.Max(fieldRect.Left + padXDip, centered);
    }

    private static double GetFontSizeDip(double zoomFactor)
        => 10.5 * ViewportCoordinateTransform.DipPerPt * zoomFactor;

    private static double GetHorizontalPaddingDip(double zoomFactor)
        => Math.Max(6.0, 5.0 * zoomFactor);

    private static double MeasureWidth(string text, double fontSizeDip)
        => string.IsNullOrEmpty(text)
            ? 0.0
            : CreateFormattedText(text, fontSizeDip, TextBrush).Width;

    private static FormattedText CreateFormattedText(string text, double fontSizeDip, IBrush brush)
        => new(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            LyricsTypeface,
            fontSizeDip,
            brush);
}
