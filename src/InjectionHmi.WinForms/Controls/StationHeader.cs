using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Operatör istasyonunun üst şeridi: makine, durum, vardiya, operatör ve saat.
/// Makine durumu renkle değil yazıyla verilir; duran makinede sebep bekleniyorsa mor işaret çıkar.
/// </summary>
internal sealed class StationHeader : Control
{
    public const int HeaderHeight = 72;

    private const int InnerPadding = 12;
    private const int StateBoxWidth = 220;
    private const int RightBlockWidth = 360;

    private MachineSnapshot? _machine;
    private string _shift = UiText.NoValue;
    private string _operatorName = UiText.NoValue;
    private bool _isWaitingForReason;
    private DateTime _nowUtc;

    public StationHeader()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        BackColor = HmiTheme.Surface;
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
        int contentHeight = Height - (2 * InnerPadding);
        int halfHeight = contentHeight / 2;

        var titleBounds = new Rectangle(InnerPadding, InnerPadding, Width - StateBoxWidth - RightBlockWidth - (4 * InnerPadding), contentHeight);
        DrawText(graphics, _machine?.Code ?? UiText.NoValue, HmiTheme.StationTitleFont, titleBounds with { Height = halfHeight + 6 }, HmiTheme.TextPrimary, TextFormatFlags.Left);
        DrawText(graphics, _machine?.Name ?? string.Empty, HmiTheme.StationTextFont, titleBounds with { Y = titleBounds.Y + halfHeight + 4, Height = halfHeight - 4 }, HmiTheme.TextSecondary, TextFormatFlags.Left);

        DrawState(graphics, new Rectangle(titleBounds.Right + InnerPadding, InnerPadding, StateBoxWidth, contentHeight));

        var rightBounds = new Rectangle(Width - RightBlockWidth - InnerPadding, InnerPadding, RightBlockWidth, contentHeight);
        DrawText(graphics, ValueFormatter.FormatShortLocalTime(_nowUtc), HmiTheme.StationTitleFont, rightBounds with { Height = halfHeight + 6 }, HmiTheme.TextPrimary, TextFormatFlags.Right);
        DrawText(graphics, UiText.StationShiftAndOperator(_shift, _operatorName), HmiTheme.CaptionFont, rightBounds with { Y = rightBounds.Y + halfHeight + 4, Height = halfHeight - 4 }, HmiTheme.TextSecondary, TextFormatFlags.Right);

        using var borderPen = new Pen(HmiTheme.Border);
        graphics.DrawLine(borderPen, 0, Height - 1, Width, Height - 1);
    }

    private void DrawState(Graphics graphics, Rectangle bounds)
    {
        MachineState state = _machine?.State ?? MachineState.Unknown;
        Color borderColor = _isWaitingForReason ? HmiTheme.Abnormal : HmiTheme.Border;

        using (var borderPen = new Pen(borderColor, _isWaitingForReason ? 3 : 1))
        {
            graphics.DrawRectangle(borderPen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        }

        string since = _machine is null
            ? string.Empty
            : UiText.StateSince(ValueFormatter.FormatShortLocalTime(_machine.StateChangedAt));

        int halfHeight = bounds.Height / 2;
        DrawText(graphics, UiText.DescribeMachineState(state), HmiTheme.StationTitleFont, bounds with { Height = halfHeight + 6 }, HmiTheme.TextPrimary, TextFormatFlags.HorizontalCenter);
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
