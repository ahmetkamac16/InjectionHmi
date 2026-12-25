using System.ComponentModel;
using System.Drawing.Drawing2D;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Genel bakış ekranındaki makine kutusu: kod ve ad, durum, en acil alarm, üç ana proses
/// değeri ve sayaçlar. Normal durumda tamamen gri; renk yalnızca alarm ve sınır dışı değerde görünür.
/// </summary>
internal sealed class MachineTile : Control
{
    public const int TileWidth = 320;
    public const int TileHeight = 290;

    private const int ContentPadding = 10;
    private const int HeaderHeight = 26;
    private const int StateHeight = 20;
    private const int GaugeSpacing = 4;
    private const int FooterHeight = 18;
    private const int AlarmIndicatorSize = 22;
    private const int UnacknowledgedBorderWidth = 3;

    // Kutuda gösterilen proses değerleri (sırasıyla).
    private static readonly string[] _summaryTagNames =
    [
        LineTagNames.CycleTime,
        LineTagNames.Cushion,
        LineTagNames.MoldTemperature,
    ];

    private MachineSnapshot? _machine;
    private TagSnapshot?[] _summaryTags = [];
    private AlarmSnapshot? _mostUrgentAlarm;
    private int _alarmCount;
    private TagSnapshot? _goodCount;
    private TagSnapshot? _scrapCount;

    public MachineTile()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        BackColor = HmiTheme.Surface;
        Size = new Size(TileWidth, TileHeight);
        Cursor = Cursors.Hand;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? MachineId => _machine?.Id;

    public void ShowMachine(MachineSnapshot machine, HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(machine);
        ArgumentNullException.ThrowIfNull(snapshot);

        IReadOnlyList<AlarmSnapshot> alarms = snapshot.GetMachineAlarms(machine.Id);

        _machine = machine;
        _summaryTags = _summaryTagNames.Select(name => snapshot.FindTag(machine.Id, name)).ToArray();
        _mostUrgentAlarm = alarms.Count > 0 ? alarms[0] : null;
        _alarmCount = alarms.Count;
        _goodCount = snapshot.FindTag(machine.Id, LineTagNames.GoodCount);
        _scrapCount = snapshot.FindTag(machine.Id, LineTagNames.ScrapCount);

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        int top = ContentPadding;
        int contentWidth = Width - (2 * ContentPadding);

        DrawHeader(graphics, new Rectangle(ContentPadding, top, contentWidth, HeaderHeight));
        top += HeaderHeight;

        DrawState(graphics, new Rectangle(ContentPadding, top, contentWidth, StateHeight));
        top += StateHeight + GaugeSpacing;

        foreach (TagSnapshot? tag in _summaryTags)
        {
            GaugeRenderer.Draw(graphics, new Rectangle(ContentPadding, top, contentWidth, GaugeRenderer.Height), tag);
            top += GaugeRenderer.Height + GaugeSpacing;
        }

        DrawCounters(graphics, new Rectangle(ContentPadding, Height - ContentPadding - FooterHeight, contentWidth, FooterHeight));
        DrawBorder(graphics);
    }

    private void DrawHeader(Graphics graphics, Rectangle bounds)
    {
        if (_machine is null)
        {
            return;
        }

        DrawText(graphics, _machine.Code, HmiTheme.TitleFont, bounds, HmiTheme.TextPrimary, TextFormatFlags.Left);

        Size codeSize = TextRenderer.MeasureText(graphics, _machine.Code, HmiTheme.TitleFont);
        var nameBounds = new Rectangle(
            bounds.Left + codeSize.Width,
            bounds.Top,
            bounds.Width - codeSize.Width - AlarmIndicatorSize - ContentPadding,
            bounds.Height);
        DrawText(graphics, _machine.Name, HmiTheme.SmallFont, nameBounds, HmiTheme.TextSecondary, TextFormatFlags.Left);

        if (_mostUrgentAlarm is null)
        {
            return;
        }

        var indicatorBounds = new Rectangle(
            bounds.Right - AlarmIndicatorSize,
            bounds.Top + ((bounds.Height - AlarmIndicatorSize) / 2),
            AlarmIndicatorSize,
            AlarmIndicatorSize);
        AlarmIndicatorRenderer.Draw(
            graphics,
            indicatorBounds,
            _mostUrgentAlarm.Priority,
            _mostUrgentAlarm.IsUnacknowledged);

        if (_alarmCount > 1)
        {
            var countBounds = new Rectangle(
                indicatorBounds.Left - AlarmIndicatorSize - 2,
                bounds.Top,
                AlarmIndicatorSize,
                bounds.Height);
            DrawText(
                graphics,
                UiText.AdditionalAlarmCount(_alarmCount - 1),
                HmiTheme.SmallFont,
                countBounds,
                HmiTheme.TextPrimary,
                TextFormatFlags.Right);
        }
    }

    private void DrawState(Graphics graphics, Rectangle bounds)
    {
        if (_machine is null)
        {
            return;
        }

        bool isFault = _machine.State == MachineState.Fault;
        DrawText(
            graphics,
            UiText.MachineStateLabel(_machine.State),
            isFault ? HmiTheme.CaptionBoldFont : HmiTheme.CaptionFont,
            bounds,
            isFault ? HmiTheme.Abnormal : HmiTheme.TextSecondary,
            TextFormatFlags.Left);
    }

    private void DrawCounters(Graphics graphics, Rectangle bounds)
    {
        if (_goodCount?.Value is not { } good || _scrapCount?.Value is not { } scrap)
        {
            return;
        }

        long goodParts = (long)good.Value;
        long scrapParts = (long)scrap.Value;
        long totalParts = goodParts + scrapParts;
        double scrapRatio = totalParts == 0 ? 0 : (double)scrapParts / totalParts;

        DrawText(
            graphics,
            UiText.ProductionCounters(
                ValueFormatter.FormatCount(goodParts),
                ValueFormatter.FormatCount(scrapParts),
                ValueFormatter.FormatPercent(scrapRatio)),
            HmiTheme.SmallFont,
            bounds,
            HmiTheme.TextSecondary,
            TextFormatFlags.Left);
    }

    private void DrawBorder(Graphics graphics)
    {
        // Onaylanmamış alarm varsa çerçeve kalınlaşır ve alarm rengini alır.
        bool hasUnacknowledgedAlarm = _mostUrgentAlarm?.IsUnacknowledged == true;
        Color color = hasUnacknowledgedAlarm ? HmiTheme.ForPriority(_mostUrgentAlarm!.Priority) : HmiTheme.Border;
        int width = hasUnacknowledgedAlarm ? UnacknowledgedBorderWidth : 1;

        using var pen = new Pen(color, width) { Alignment = PenAlignment.Inset };
        graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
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
