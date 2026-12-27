using System.Globalization;
using Avalonia;
using Avalonia.Media;
using ByzWrite.Application.Editing;

namespace ByzWrite.Desktop.Controls;

/// <summary>
/// Renders and hit-tests the Melodos-style floating Neume Mode popup menu anchored near the caret.
/// </summary>
internal static class NeumeMenuOverlayRenderer
{
    private const double MenuWidth = 228.0;
    private const double SubmenuWidth = 248.0;
    private const double HeaderHeight = 24.0;
    private const double RowHeight = 24.0;
    private const double Padding = 6.0;
    private const double MenuGap = 4.0;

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

        if (state.IsSubmenuOpen && state.ActiveTopItem.HasSubItems)
        {
            var subRect = ComputeSubmenuRect(state, primaryRect, surfaceBoundsDip);
            DrawMenuCard(
                context,
                subRect,
                state.ActiveTopItem.Label,
                state.ActiveTopItem.SubItems,
                state.SubmenuSelectedIndex!.Value);
        }
    }

    public static NeumeMenuItem? HitTest(
        NeumeMenuState state,
        Rect caretRectDip,
        Size surfaceBoundsDip,
        Point pointDip)
    {
        var primaryRect = ComputePrimaryMenuRect(state, caretRectDip, surfaceBoundsDip);

        if (state.IsSubmenuOpen && state.ActiveTopItem.HasSubItems)
        {
            var subRect = ComputeSubmenuRect(state, primaryRect, surfaceBoundsDip);
            if (subRect.Contains(pointDip))
            {
                return HitTestItems(subRect, state.ActiveTopItem.SubItems, pointDip);
            }
        }

        if (primaryRect.Contains(pointDip))
        {
            return HitTestItems(primaryRect, state.Menu.Items, pointDip);
        }

        return null;
    }

    private static NeumeMenuItem? HitTestItems(
        Rect cardRect,
        System.Collections.Immutable.ImmutableArray<NeumeMenuItem> items,
        Point pointDip)
    {
        var listTop = cardRect.Y + HeaderHeight + Padding;
        var index = (int)Math.Floor((pointDip.Y - listTop) / RowHeight);
        if (index >= 0 && index < items.Length)
        {
            return items[index];
        }

        return null;
    }

    private static Rect ComputePrimaryMenuRect(
        NeumeMenuState state,
        Rect caretRectDip,
        Size surfaceBoundsDip)
    {
        var height = HeaderHeight + (Padding * 2) + (state.Menu.Items.Length * RowHeight);
        var x = caretRectDip.Right + 6.0;
        var y = caretRectDip.Bottom + 4.0;

        if (surfaceBoundsDip.Width > MenuWidth + 8.0 && x + MenuWidth > surfaceBoundsDip.Width - 6.0)
        {
            x = Math.Max(6.0, caretRectDip.Left - MenuWidth - 6.0);
        }

        if (surfaceBoundsDip.Height > height + 8.0 && y + height > surfaceBoundsDip.Height - 6.0)
        {
            y = Math.Max(6.0, caretRectDip.Top - height - 4.0);
        }

        return new Rect(Math.Max(4.0, x), Math.Max(4.0, y), MenuWidth, height);
    }

    private static Rect ComputeSubmenuRect(
        NeumeMenuState state,
        Rect primaryRect,
        Size surfaceBoundsDip)
    {
        var subItems = state.ActiveTopItem.SubItems;
        var height = HeaderHeight + (Padding * 2) + (subItems.Length * RowHeight);
        var x = primaryRect.Right + MenuGap;
        var y = primaryRect.Y + HeaderHeight + (state.SelectedIndex * RowHeight);

        if (surfaceBoundsDip.Width > SubmenuWidth + 8.0 && x + SubmenuWidth > surfaceBoundsDip.Width - 6.0)
        {
            x = Math.Max(6.0, primaryRect.Left - SubmenuWidth - MenuGap);
        }

        if (surfaceBoundsDip.Height > height + 8.0 && y + height > surfaceBoundsDip.Height - 6.0)
        {
            y = Math.Max(6.0, surfaceBoundsDip.Height - height - 6.0);
        }

        return new Rect(Math.Max(4.0, x), Math.Max(4.0, y), SubmenuWidth, height);
    }

    private static void DrawMenuCard(
        DrawingContext context,
        Rect rect,
        string title,
        System.Collections.Immutable.ImmutableArray<NeumeMenuItem> items,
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
            HeaderTextBrush);
        context.DrawText(headerText, new Point(rect.X + 10.0, rect.Y + 5.0));

        // Rows
        var y = rect.Y + HeaderHeight + Padding;
        for (var i = 0; i < items.Length; i++)
        {
            var item = items[i];
            var isSelected = i == selectedIndex;
            var isDisabled = item.IsSubmenu && !item.HasSubItems;
            var rowRect = new Rect(rect.X + 4.0, y, rect.Width - 8.0, RowHeight - 2.0);

            if (isSelected)
            {
                context.DrawRectangle(SelectedRowFill, SelectedRowPen, rowRect, 4, 4);
            }

            var labelText = isDisabled ? $"{item.Label} (none yet)" : item.Label;
            var formattedLabel = new FormattedText(
                labelText,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                ItemTypeface,
                11.5,
                isDisabled ? DisabledTextBrush : ItemTextBrush);
            context.DrawText(formattedLabel, new Point(rowRect.X + 6.0, rowRect.Y + 3.0));

            if (!isDisabled && !string.IsNullOrEmpty(item.ShortcutHint))
            {
                var badgeText = new FormattedText(
                    item.ShortcutHint,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    BadgeTypeface,
                    10.0,
                    ShortcutBadgeText);
                var badgeW = Math.Max(18.0, badgeText.Width + 8.0);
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
