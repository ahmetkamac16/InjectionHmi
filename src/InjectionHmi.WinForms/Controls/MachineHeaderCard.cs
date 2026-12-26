using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Makine detay ekranının başlık kartı: durum simgesi, makine kodu ve adı, durum ve ne zamandan
/// beri bu durumda olduğu. Arıza durumu mor (anormal) gösterilir.
/// </summary>
internal sealed class MachineHeaderCard : CardControl
{
    public const int CardHeight = 64;

    private const int InnerPadding = 14;
    private const int IconSize = 24;

    private MachineSnapshot? _machine;

    public MachineHeaderCard()
    {
        Height = CardHeight;
    }

    public void ShowMachine(MachineSnapshot? machine)
    {
        if (Equals(_machine, machine))
        {
            return;
        }

        _machine = machine;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        int contentHeight = Height - (2 * InnerPadding) - HmiTheme.ShadowOffset;
        var content = new Rectangle(InnerPadding, InnerPadding, Width - (2 * InnerPadding) - HmiTheme.ShadowOffset, contentHeight);

        if (_machine is null)
        {
            DrawText(graphics, UiText.NoValue, HmiTheme.HeaderTitleFont, content, HmiTheme.TextMuted, TextFormatFlags.Left);
            return;
        }

        bool isFault = _machine.State == MachineState.Fault;
        Color stateColor = isFault ? HmiTheme.Abnormal : HmiTheme.TextPrimary;

        var iconBounds = new Rectangle(content.Left, content.Top + ((content.Height - IconSize) / 2), IconSize, IconSize);
        HmiDrawing.DrawStateIcon(graphics, _machine.State, iconBounds, stateColor);

        int left = iconBounds.Right + HmiTheme.Spacing;
        Size codeSize = TextRenderer.MeasureText(graphics, _machine.Code, HmiTheme.HeaderTitleFont);
        DrawText(graphics, _machine.Code, HmiTheme.HeaderTitleFont, new Rectangle(left, content.Top, codeSize.Width, content.Height), HmiTheme.TextPrimary, TextFormatFlags.Left);

        left += codeSize.Width + HmiTheme.Spacing;
        DrawText(graphics, _machine.Name, HmiTheme.BannerFont, new Rectangle(left, content.Top, content.Right - left, content.Height), HmiTheme.TextSecondary, TextFormatFlags.Left);

        string state = UiText.DescribeMachineState(_machine.State);
        string since = UiText.StateSince(ValueFormatter.FormatShortLocalTime(_machine.StateChangedAt));
        DrawText(graphics, UiText.HeaderState(state, since), isFault ? HmiTheme.BannerBoldFont : HmiTheme.BannerFont, content, stateColor, TextFormatFlags.Right);
    }

    private static void DrawText(Graphics graphics, string text, Font font, Rectangle bounds, Color color, TextFormatFlags alignment)
    {
        TextRenderer.DrawText(
            graphics,
            text,
            font,
            bounds,
            color,
            alignment | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}
