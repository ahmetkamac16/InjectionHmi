using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Her ekranın üstündeki alarm bandı: operatörün en önce ilgilenmesi gereken alarmı,
/// yapması gereken aksiyonu ve diğer alarmların sayısını gösterir. Bant gri kalır;
/// yalnızca öncelik simgesi renklidir.
/// </summary>
internal sealed class AlarmBanner : Control
{
    public const int BannerHeight = 46;

    private const int ContentPadding = HmiTheme.SpacingLarge;
    private const int IndicatorSize = 22;
    private const int RightColumnWidth = 260;
    private const int BottomBorderWidth = 1;

    private AlarmSnapshot? _alarm;
    private string? _machineCode;
    private int _otherAlarmCount;

    public AlarmBanner()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        BackColor = HmiTheme.Surface;
        Height = BannerHeight;
    }

    public void ShowAlarms(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        IReadOnlyList<AlarmSnapshot> alarms = snapshot.Alarms.OrderByUrgency();

        _alarm = alarms.Count > 0 ? alarms[0] : null;
        _machineCode = snapshot.FindMachineCode(_alarm?.MachineId);
        _otherAlarmCount = Math.Max(0, alarms.Count - 1);

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        var content = new Rectangle(ContentPadding, 0, Width - (2 * ContentPadding), Height - BottomBorderWidth);

        using (var borderPen = new Pen(HmiTheme.Border, BottomBorderWidth))
        {
            graphics.DrawLine(borderPen, 0, Height - 1, Width, Height - 1);
        }

        if (_alarm is null)
        {
            DrawText(graphics, UiText.NoActiveAlarms, HmiTheme.BannerFont, content, HmiTheme.TextSecondary, TextFormatFlags.Left);
            return;
        }

        var indicatorBounds = new Rectangle(
            content.Left,
            content.Top + ((content.Height - IndicatorSize) / 2),
            IndicatorSize,
            IndicatorSize);
        AlarmIndicatorRenderer.Draw(graphics, indicatorBounds, _alarm.Priority, _alarm.IsUnacknowledged);

        var messageBounds = new Rectangle(
            indicatorBounds.Right + ContentPadding,
            content.Top,
            content.Width - IndicatorSize - ContentPadding - RightColumnWidth,
            content.Height);
        DrawText(
            graphics,
            UiText.AlarmBannerMessage(_machineCode, _alarm.Message, _alarm.OperatorAction),
            _alarm.IsUnacknowledged ? HmiTheme.BannerBoldFont : HmiTheme.BannerFont,
            messageBounds,
            _alarm.IsActive ? HmiTheme.TextPrimary : HmiTheme.TextSecondary,
            TextFormatFlags.Left);

        var detailsBounds = new Rectangle(content.Right - RightColumnWidth, content.Top, RightColumnWidth, content.Height);
        DrawText(
            graphics,
            UiText.AlarmBannerDetails(
                ValueFormatter.FormatLocalTime(_alarm.RaisedAt),
                _alarm.IsUnacknowledged,
                _otherAlarmCount),
            HmiTheme.BannerFont,
            detailsBounds,
            HmiTheme.TextSecondary,
            TextFormatFlags.Right);
    }

    private static void DrawText(
        Graphics graphics,
        string text,
        Font font,
        Rectangle bounds,
        Color color,
        TextFormatFlags alignment)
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
