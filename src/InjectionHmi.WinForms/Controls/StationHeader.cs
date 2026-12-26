using System.Drawing.Drawing2D;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Operatör istasyonunun üst şeridi: makine, durum, vardiya, operatör ve saat.
/// Makine durumu renkle değil simge ve yazıyla verilir; duran makinede sebep bekleniyorsa mor işaret çıkar.
/// </summary>
internal sealed class StationHeader : CardControl
{
    public const int HeaderHeight = 80;

    private const int InnerPadding = 14;
    private const int StateIconSize = 22;
    private const int StateBoxWidth = 220;
    private const int RightBlockWidth = 360;

    private MachineSnapshot? _machine;
    private string _shift = UiText.NoValue;
    private string _operatorName = UiText.NoValue;
    private bool _isWaitingForReason;
    private DateTime _nowUtc;

    public StationHeader()
    {
        Height = HeaderHeight;
    }

    public void ShowMachine(MachineSnapshot? machine, DateTime nowUtc)
    {
        _machine = machine;
        _nowUtc = nowUtc;
        Invalidate();
    }

    public void ShowShift(string shift, string operatorName, bool isWaitingForReason)
    {
        _shift = shift;
        _operatorName = operatorName;
        _isWaitingForReason = isWaitingForReason;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        int contentHeight = Height - (2 * InnerPadding) - HmiTheme.ShadowOffset;
        int halfHeight = contentHeight / 2;

        var titleBounds = new Rectangle(InnerPadding, InnerPadding, Width - StateBoxWidth - RightBlockWidth - (4 * InnerPadding), contentHeight);
        DrawText(graphics, _machine?.Code ?? UiText.NoValue, HmiTheme.StationTitleFont, titleBounds with { Height = halfHeight + 6 }, HmiTheme.TextPrimary, TextFormatFlags.Left);
        DrawText(graphics, _machine?.Name ?? string.Empty, HmiTheme.StationTextFont, titleBounds with { Y = titleBounds.Y + halfHeight + 4, Height = halfHeight - 4 }, HmiTheme.TextSecondary, TextFormatFlags.Left);

        DrawState(graphics, new Rectangle(titleBounds.Right + InnerPadding, InnerPadding, StateBoxWidth, contentHeight));

        var rightBounds = new Rectangle(Width - RightBlockWidth - InnerPadding - HmiTheme.ShadowOffset, InnerPadding, RightBlockWidth, contentHeight);
        DrawText(graphics, ValueFormatter.FormatShortLocalTime(_nowUtc), HmiTheme.StationTitleFont, rightBounds with { Height = halfHeight + 6 }, HmiTheme.TextPrimary, TextFormatFlags.Right);
        DrawText(graphics, UiText.StationShiftAndOperator(_shift, _operatorName), HmiTheme.CaptionFont, rightBounds with { Y = rightBounds.Y + halfHeight + 4, Height = halfHeight - 4 }, HmiTheme.TextSecondary, TextFormatFlags.Right);
    }

    private void DrawState(Graphics graphics, Rectangle bounds)
    {
        MachineState state = _machine?.State ?? MachineState.Unknown;
        Color borderColor = _isWaitingForReason ? HmiTheme.Abnormal : HmiTheme.Border;

        using (GraphicsPath path = HmiDrawing.CreateRoundedRectangle(bounds, HmiTheme.CornerRadius))
        using (var fillBrush = new SolidBrush(HmiTheme.SurfaceAlternate))
        using (var borderPen = new Pen(borderColor, _isWaitingForReason ? 3 : 1))
        {
            SmoothingMode previousMode = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.FillPath(fillBrush, path);
            graphics.DrawPath(borderPen, path);
            graphics.SmoothingMode = previousMode;
        }

        string since = _machine is null
            ? string.Empty
            : UiText.StateSince(ValueFormatter.FormatShortLocalTime(_machine.StateChangedAt));

        int halfHeight = bounds.Height / 2;
        string stateText = UiText.DescribeMachineState(state);
        Size stateSize = TextRenderer.MeasureText(graphics, stateText, HmiTheme.StationTitleFont);
        int stateLeft = bounds.Left + ((bounds.Width - stateSize.Width - StateIconSize - HmiTheme.SpacingSmall) / 2);
        var iconBounds = new Rectangle(stateLeft, bounds.Top + ((halfHeight + 6 - StateIconSize) / 2), StateIconSize, StateIconSize);
        HmiDrawing.DrawStateIcon(graphics, state, iconBounds, HmiTheme.TextPrimary);
        DrawText(graphics, stateText, HmiTheme.StationTitleFont, new Rectangle(iconBounds.Right + HmiTheme.SpacingSmall, bounds.Top, stateSize.Width + 4, halfHeight + 6), HmiTheme.TextPrimary, TextFormatFlags.Left);
        DrawText(
            graphics,
            _isWaitingForReason ? UiText.ReasonRequiredShort : since,
            _isWaitingForReason ? HmiTheme.CaptionBoldFont : HmiTheme.CaptionFont,
            bounds with { Y = bounds.Y + halfHeight + 2, Height = halfHeight - 4 },
            _isWaitingForReason ? HmiTheme.Abnormal : HmiTheme.TextSecondary,
            TextFormatFlags.HorizontalCenter);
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
