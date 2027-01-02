using System.Collections.Immutable;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using ByzWrite.Application.Editing;

namespace ByzWrite.Desktop.Controls;

/// <summary>
/// Renders and hit-tests the Melodos-style floating Neume Mode popup menu, submenu, and placement card anchored near the caret.
/// </summary>
internal static class NeumeMenuOverlayRenderer
{
    private const double MenuWidth = 228.0;
    private const double MinSubmenuWidth = 248.0;
    private const double MaxSubmenuWidth = 360.0;
    private const double PlacementWidth = 176.0;
    private const double HeaderHeight = 24.0;
    private const double RowHeight = 24.0;
    private const double Padding = 6.0;
    private const double MenuGap = 4.0;
    private const double SurfaceMargin = 6.0;

    private static readonly IBrush CardBackground = new SolidColorBrush(Color.FromRgb(255, 255, 255));
    private static readonly IBrush HeaderBackground = new SolidColorBrush(Color.FromRgb(245, 243, 240));
    private static readonly IPen CardBorderPen = new Pen(new SolidColorBrush(Color.FromRgb(196, 190, 182)), 1.0);
    private static readonly IBrush ShadowBrush = new SolidColorBrush(Color.FromArgb(32, 0, 0, 0));
    private static readonly IBrush SelectedRowFill = new SolidColorBrush(Color.FromRgb(253, 232, 232));
    private static readonly IPen SelectedRowPen = new Pen(new SolidColorBrush(Color.FromRgb(185, 58, 58)), 1.0);
    private static readonly IBrush HeaderTextBrush = new SolidColorBrush(Color.FromRgb(92, 84, 76));
    private static readonly IBrush ItemTextBrush = new SolidColorBrush(Color.FromRgb(30, 30, 34));
    private static readonly IBrush DisabledTextBrush = new SolidColorBrush(Color.FromRgb(150, 146, 140));
    private static readonly IBrush ShortcutBadgeFill = new SolidColorBrush(Color.FromRgb(240, 238, 235));
    private static readonly IBrush ShortcutBadgeText = new SolidColorBrush(Color.FromRgb(96, 88, 82));

    private static readonly Typeface HeaderTypeface = new(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);
    private static readonly Typeface ItemTypeface = new(FontFamily.Default, FontStyle.Normal, FontWeight.Normal);
    private static readonly Typeface BadgeTypeface = new(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);

    public static void Render(
        DrawingContext context,
        NeumeMenuState state,
        Rect caretRectDip,
        Size surfaceBoundsDip)
    {
        var primaryRect = ComputePrimaryMenuRect(state, caretRectDip, surfaceBoundsDip);
        DrawMenuCard(
            context,
            primaryRect,
            $"{state.Menu.Title}  [{state.Menu.TriggerLabel}]",
            state.Menu.Items,
            state.SelectedIndex);

        Rect? subRect = null;
        if (state.IsSubmenuOpen && state.ActiveTopItem.HasSubItems)
        {
            subRect = ComputeSubmenuRect(state, primaryRect, surfaceBoundsDip);
            DrawMenuCard(
                context,
                subRect.Value,
                state.ActiveTopItem.Label,
                state.ActiveTopItem.SubItems,
                state.SubmenuSelectedIndex!.Value);
        }

        if (state.PlacementPrompt is { } prompt)
        {
            var anchorRect = subRect ?? primaryRect;
            var placementRect = ComputePlacementRect(anchorRect, state, surfaceBoundsDip);
            DrawMenuCard(
                context,
                placementRect,
                $"{prompt.SignLabel} — Placement",
                NeumePlacementPromptState.Options,
                prompt.SelectedIndex);
        }
    }

    public static NeumeMenuItem? HitTest(
        NeumeMenuState state,
        Rect caretRectDip,
        Size surfaceBoundsDip,
        Point pointDip)
    {
        var primaryRect = ComputePrimaryMenuRect(state, caretRectDip, surfaceBoundsDip);
        Rect? subRect = null;

        if (state.IsSubmenuOpen && state.ActiveTopItem.HasSubItems)
        {
            subRect = ComputeSubmenuRect(state, primaryRect, surfaceBoundsDip);
        }

        if (state.PlacementPrompt is { } prompt)
        {
            var anchorRect = subRect ?? primaryRect;
            var placementRect = ComputePlacementRect(anchorRect, state, surfaceBoundsDip);
            if (placementRect.Contains(pointDip))
            {
                return HitTestItems(
                    placementRect,
                    NeumePlacementPromptState.Options,
                    prompt.SelectedIndex,
                    pointDip);
            }
        }

        if (subRect is { } sr && sr.Contains(pointDip))
        {
            return HitTestItems(
                sr,
                state.ActiveTopItem.SubItems,
                state.SubmenuSelectedIndex!.Value,
                pointDip);
        }

        if (primaryRect.Contains(pointDip))
        {
            return HitTestItems(primaryRect, state.Menu.Items, state.SelectedIndex, pointDip);
        }

        return null;
    }

    private static NeumeMenuItem? HitTestItems(
        Rect cardRect,
        ImmutableArray<NeumeMenuItem> items,
        int selectedIndex,
        Point pointDip)
    {
        var maxBodyHeight = Math.Max(RowHeight, cardRect.Height - HeaderHeight - (Padding * 2));
        var (startIndex, visibleCount) = ComputeVisibleWindow(items.Length, selectedIndex, maxBodyHeight);
        var listTop = cardRect.Y + HeaderHeight + Padding;
        var rowOffset = (int)Math.Floor((pointDip.Y - listTop) / RowHeight);
        if (rowOffset >= 0 && rowOffset < visibleCount)
        {
            var index = startIndex + rowOffset;
            if (index >= 0 && index < items.Length)
            {
                return items[index];
            }
        }

        return null;
    }

    private static (int StartIndex, int VisibleCount) ComputeVisibleWindow(
        int itemCount,
        int selectedIndex,
        double maxBodyHeight)
    {
        if (itemCount <= 0)
        {
            return (0, 0);
        }

        var maxVisible = Math.Max(1, (int)Math.Floor(maxBodyHeight / RowHeight));
        if (itemCount <= maxVisible)
        {
            return (0, itemCount);
        }

        var clampedSelected = Math.Clamp(selectedIndex, 0, itemCount - 1);
        var start = Math.Clamp(clampedSelected - (maxVisible / 2), 0, itemCount - maxVisible);
        return (start, maxVisible);
    }

    private static double ComputeCardHeight(int itemCount, Size surfaceBoundsDip)
    {
        var desired = HeaderHeight + (Padding * 2) + (itemCount * RowHeight);
        var maxHeight = surfaceBoundsDip.Height > HeaderHeight + (Padding * 2) + RowHeight + (SurfaceMargin * 2)
            ? surfaceBoundsDip.Height - (SurfaceMargin * 2)
            : desired;
        return Math.Min(desired, maxHeight);
    }

    private static double ComputeSubmenuWidth(ImmutableArray<NeumeMenuItem> items)
    {
        var maxWidth = MinSubmenuWidth;
        foreach (var item in items)
        {
            var labelText = new FormattedText(
                item.Label,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                ItemTypeface,
                11.5,
                ItemTextBrush);

            var badgeWidth = 0.0;
            if (!string.IsNullOrEmpty(item.ShortcutHint))
            {
                var badgeText = new FormattedText(
                    item.ShortcutHint,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    BadgeTypeface,
                    10.0,
                    ShortcutBadgeText);
                badgeWidth = Math.Max(18.0, badgeText.Width + 8.0) + 12.0;
            }

            var needed = labelText.Width + badgeWidth + 28.0;
            if (needed > maxWidth)
            {
                maxWidth = needed;
            }
        }

        return Math.Min(maxWidth, MaxSubmenuWidth);
    }

    private static Rect ComputePrimaryMenuRect(
        NeumeMenuState state,
        Rect caretRectDip,
        Size surfaceBoundsDip)
    {
        var height = ComputeCardHeight(state.Menu.Items.Length, surfaceBoundsDip);
        var x = caretRectDip.Right + SurfaceMargin;
        var y = caretRectDip.Bottom + 4.0;

        if (surfaceBoundsDip.Width > MenuWidth + 8.0 && x + MenuWidth > surfaceBoundsDip.Width - SurfaceMargin)
        {
            x = Math.Max(SurfaceMargin, caretRectDip.Left - MenuWidth - SurfaceMargin);
        }

        if (surfaceBoundsDip.Height > height + 8.0 && y + height > surfaceBoundsDip.Height - SurfaceMargin)
        {
            y = Math.Max(SurfaceMargin, caretRectDip.Top - height - 4.0);
        }

        return new Rect(Math.Max(4.0, x), Math.Max(4.0, y), MenuWidth, height);
    }

    private static Rect ComputeSubmenuRect(
        NeumeMenuState state,
        Rect primaryRect,
        Size surfaceBoundsDip)
    {
        var subItems = state.ActiveTopItem.SubItems;
        var width = ComputeSubmenuWidth(subItems);
        var height = ComputeCardHeight(subItems.Length, surfaceBoundsDip);
        var x = primaryRect.Right + MenuGap;
        var y = primaryRect.Y + HeaderHeight + (state.SelectedIndex * RowHeight);

        if (surfaceBoundsDip.Width > width + 8.0 && x + width > surfaceBoundsDip.Width - SurfaceMargin)
        {
            x = Math.Max(SurfaceMargin, primaryRect.Left - width - MenuGap);
        }

        if (surfaceBoundsDip.Height > height + 8.0 && y + height > surfaceBoundsDip.Height - SurfaceMargin)
        {
            y = Math.Max(SurfaceMargin, surfaceBoundsDip.Height - height - SurfaceMargin);
        }

        return new Rect(Math.Max(4.0, x), Math.Max(4.0, y), width, height);
    }

    private static Rect ComputePlacementRect(
        Rect anchorRect,
        NeumeMenuState state,
        Size surfaceBoundsDip)
    {
        var height = ComputeCardHeight(NeumePlacementPromptState.Options.Length, surfaceBoundsDip);
        var rowIndex = state.IsSubmenuOpen ? state.SubmenuSelectedIndex!.Value : state.SelectedIndex;
        var x = anchorRect.Right + MenuGap;
        var y = anchorRect.Y + HeaderHeight + Math.Min(rowIndex * RowHeight, Math.Max(0.0, anchorRect.Height - HeaderHeight - RowHeight));

        if (surfaceBoundsDip.Width > PlacementWidth + 8.0 && x + PlacementWidth > surfaceBoundsDip.Width - SurfaceMargin)
        {
            x = Math.Max(SurfaceMargin, anchorRect.Left - PlacementWidth - MenuGap);
        }

        if (surfaceBoundsDip.Height > height + 8.0 && y + height > surfaceBoundsDip.Height - SurfaceMargin)
        {
            y = Math.Max(SurfaceMargin, surfaceBoundsDip.Height - height - SurfaceMargin);
        }

        return new Rect(Math.Max(4.0, x), Math.Max(4.0, y), PlacementWidth, height);
    }

    private static void DrawMenuCard(
        DrawingContext context,
        Rect rect,
        string title,
        ImmutableArray<NeumeMenuItem> items,
        int selectedIndex)
    {
        // Drop shadow
        var shadowRect = new Rect(rect.X + 2.0, rect.Y + 3.0, rect.Width, rect.Height);
        context.DrawRectangle(ShadowBrush, null, shadowRect, 6, 6);

        // Card background & border
        context.DrawRectangle(CardBackground, CardBorderPen, rect, 6, 6);

        // Header bar
        var headerRect = new Rect(rect.X + 1.0, rect.Y + 1.0, rect.Width - 2.0, HeaderHeight);
        context.DrawRectangle(HeaderBackground, null, headerRect, 5, 5);

        var headerText = new FormattedText(
            title,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            HeaderTypeface,
            11.0,
            HeaderTextBrush)
        {
            MaxTextWidth = Math.Max(20.0, rect.Width - 20.0),
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis,
        };
        context.DrawText(headerText, new Point(rect.X + 10.0, rect.Y + 5.0));

        // Windowed rows for tall submenus
        var maxBodyHeight = Math.Max(RowHeight, rect.Height - HeaderHeight - (Padding * 2));
        var (startIndex, visibleCount) = ComputeVisibleWindow(items.Length, selectedIndex, maxBodyHeight);
        var y = rect.Y + HeaderHeight + Padding;

        for (var offset = 0; offset < visibleCount; offset++)
        {
            var i = startIndex + offset;
            var item = items[i];
            var isSelected = i == selectedIndex;
            var isDisabled = item.IsSubmenu && !item.HasSubItems && !item.AnchorRole.HasValue && item.QuickKey is null;
            var rowRect = new Rect(rect.X + 4.0, y, rect.Width - 8.0, RowHeight - 2.0);

            if (isSelected)
            {
                context.DrawRectangle(SelectedRowFill, SelectedRowPen, rowRect, 4, 4);
            }

            double badgeReserve = 0.0;
            FormattedText? badgeText = null;
            double badgeW = 0.0;

            if (!isDisabled && !string.IsNullOrEmpty(item.ShortcutHint))
            {
                badgeText = new FormattedText(
                    item.ShortcutHint,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    BadgeTypeface,
                    10.0,
                    ShortcutBadgeText);
                badgeW = Math.Max(18.0, badgeText.Width + 8.0);
                badgeReserve = badgeW + 10.0;
            }

            var labelText = isDisabled ? $"{item.Label} (none yet)" : item.Label;
            var formattedLabel = new FormattedText(
                labelText,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                ItemTypeface,
                11.5,
                isDisabled ? DisabledTextBrush : ItemTextBrush)
            {
                MaxTextWidth = Math.Max(20.0, rowRect.Width - 12.0 - badgeReserve),
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
            };
            context.DrawText(formattedLabel, new Point(rowRect.X + 6.0, rowRect.Y + 3.0));

            if (badgeText is not null)
            {
                var badgeH = 16.0;
                var badgeRect = new Rect(
                    rowRect.Right - badgeW - 4.0,
                    rowRect.Y + 3.0,
                    badgeW,
                    badgeH);
                context.DrawRectangle(ShortcutBadgeFill, null, badgeRect, 3, 3);
                context.DrawText(
                    badgeText,
                    new Point(badgeRect.X + ((badgeW - badgeText.Width) * 0.5), badgeRect.Y + 1.0));
            }

            y += RowHeight;
        }
    }
}
