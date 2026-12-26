using System.ComponentModel;
using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.Core.WorkOrders;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Genel bakış ekranındaki makine kartı: kod ve ad, durum simgesi, en acil alarm, üç ana proses
/// değeri, aktif iş emrinin ilerlemesi ve vardiya OEE'si. Normal durumda tamamen gri; renk
/// yalnızca alarm ve sınır dışı değerde görünür.
/// </summary>
internal sealed class MachineTile : CardControl
{
    public const int TileWidth = 320;
    public const int TileHeight = 350;

    private const int ContentPadding = 12;
    private const int HeaderHeight = 26;
    private const int StateHeight = 22;
    private const int StateIconSize = 14;
    private const int GaugeSpacing = 4;
    private const int SectionSpacing = 6;
    private const int LineHeight = 18;
    private const int ProgressBarHeight = 6;
    private const int AlarmIndicatorSize = 22;
    private const int UnacknowledgedBorderWidth = 3;

    // Kartta gösterilen proses değerleri (sırasıyla).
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
    private OeeResult? _shiftKpi;
    private WorkOrderSummary? _activeOrder;
    private bool _isProductionLoaded;

    public MachineTile()
    {
        Size = new Size(TileWidth, TileHeight);
        Cursor = Cursors.Hand;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? MachineId => _machine?.Id;

    // Onaylanmamış alarm varsa çerçeve kalınlaşır ve alarm rengini alır.
    protected override Color CardBorderColor =>
        _mostUrgentAlarm is { IsUnacknowledged: true } alarm ? HmiTheme.ForPriority(alarm.Priority) : HmiTheme.Border;

    protected override float CardBorderWidth =>
        _mostUrgentAlarm is { IsUnacknowledged: true } ? UnacknowledgedBorderWidth : 1F;

    public void ShowMachine(MachineSnapshot machine, HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(machine);
        ArgumentNullException.ThrowIfNull(snapshot);

        IReadOnlyList<AlarmSnapshot> alarms = snapshot.GetMachineAlarms(machine.Id);

        _machine = machine;
        _summaryTags = _summaryTagNames.Select(name => snapshot.FindTag(machine.Id, name)).ToArray();
        _mostUrgentAlarm = alarms.Count > 0 ? alarms[0] : null;
        _alarmCount = alarms.Count;

        Invalidate();
    }

    /// <summary>Makinenin bu vardiyadaki OEE'si; henüz yüklenmediyse null.</summary>
    public void ShowKpi(OeeResult? shiftKpi)
    {
        _shiftKpi = shiftKpi;
        Invalidate();
    }

    /// <summary>Makinenin aktif iş emri; aktif iş emri yoksa null.</summary>
    public void ShowWorkOrder(WorkOrderSummary? activeOrder)
    {
        _activeOrder = activeOrder;
        _isProductionLoaded = true;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        int top = ContentPadding;
        int contentWidth = Width - (2 * ContentPadding) - HmiTheme.ShadowOffset;

        DrawHeader(graphics, new Rectangle(ContentPadding, top, contentWidth, HeaderHeight));
        top += HeaderHeight;

        DrawState(graphics, new Rectangle(ContentPadding, top, contentWidth, StateHeight));
        top += StateHeight + SectionSpacing;

        foreach (TagSnapshot? tag in _summaryTags)
        {
            GaugeRenderer.Draw(graphics, new Rectangle(ContentPadding, top, contentWidth, GaugeRenderer.Height), tag);
            top += GaugeRenderer.Height + GaugeSpacing;
        }

        DrawDivider(graphics, top, contentWidth);
        top += SectionSpacing;

        DrawWorkOrder(graphics, new Rectangle(ContentPadding, top, contentWidth, LineHeight + ProgressBarHeight + 4));

        int footerTop = Height - ContentPadding - HmiTheme.ShadowOffset - (2 * LineHeight);
        DrawShiftKpi(graphics, new Rectangle(ContentPadding, footerTop, contentWidth, 2 * LineHeight));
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
            bounds.Width - codeSize.Width - (2 * AlarmIndicatorSize) - ContentPadding,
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
        Color color = isFault ? HmiTheme.Abnormal : HmiTheme.TextSecondary;

        var iconBounds = new Rectangle(bounds.Left, bounds.Top + ((bounds.Height - StateIconSize) / 2), StateIconSize, StateIconSize);
        HmiDrawing.DrawStateIcon(graphics, _machine.State, iconBounds, color);

        var textBounds = new Rectangle(iconBounds.Right + HmiTheme.SpacingSmall, bounds.Top, bounds.Width - StateIconSize - HmiTheme.SpacingSmall, bounds.Height);
        DrawText(
            graphics,
            UiText.DescribeMachineState(_machine.State),
            isFault ? HmiTheme.CaptionBoldFont : HmiTheme.CaptionFont,
            textBounds,
            color,
            TextFormatFlags.Left);

        DrawText(
            graphics,
            UiText.StateSince(ValueFormatter.FormatShortLocalTime(_machine.StateChangedAt)),
            HmiTheme.SmallFont,
            textBounds,
            HmiTheme.TextMuted,
            TextFormatFlags.Right);
    }

    private void DrawWorkOrder(Graphics graphics, Rectangle bounds)
    {
        var textBounds = bounds with { Height = LineHeight };

        if (_activeOrder is not { } order)
        {
            string text = _isProductionLoaded ? UiText.NoActiveWorkOrder : UiText.WorkOrderLoading;
            DrawText(graphics, text, HmiTheme.SmallFont, textBounds, HmiTheme.TextMuted, TextFormatFlags.Left);
            return;
        }

        DrawText(
            graphics,
            UiText.TileWorkOrder(order.OrderNumber, order.ProductName),
            HmiTheme.CaptionFont,
            textBounds,
            HmiTheme.TextPrimary,
            TextFormatFlags.Left);
        DrawText(
            graphics,
            UiText.GoodOfPlanned(ValueFormatter.FormatCount(order.GoodQuantity), ValueFormatter.FormatCount(order.PlannedQuantity)),
            HmiTheme.CaptionBoldFont,
            textBounds,
            HmiTheme.TextPrimary,
            TextFormatFlags.Right);

        var bar = new Rectangle(bounds.Left, textBounds.Bottom + 2, bounds.Width, ProgressBarHeight);
        HmiDrawing.DrawProgressBar(graphics, bar, order.Progress);
    }

    private void DrawShiftKpi(Graphics graphics, Rectangle bounds)
    {
        var firstLine = bounds with { Height = LineHeight };
        var secondLine = bounds with { Y = bounds.Y + LineHeight, Height = LineHeight };

        if (_shiftKpi is null)
        {
            DrawText(graphics, UiText.KpiLoading, HmiTheme.SmallFont, firstLine, HmiTheme.TextMuted, TextFormatFlags.Left);
            return;
        }

        DrawText(
            graphics,
            UiText.TileKpi(
                ValueFormatter.FormatPercent(_shiftKpi.Oee),
                ValueFormatter.FormatPercent(_shiftKpi.Availability),
                ValueFormatter.FormatPercent(_shiftKpi.Performance),
                ValueFormatter.FormatPercent(_shiftKpi.Quality)),
            HmiTheme.CaptionBoldFont,
            firstLine,
            HmiTheme.TextPrimary,
            TextFormatFlags.Left);

        DrawText(
            graphics,
            UiText.ShiftGoodAndScrap(
                ValueFormatter.FormatCount(_shiftKpi.GoodCount),
                ValueFormatter.FormatCount(_shiftKpi.ScrapCount)),
            HmiTheme.SmallFont,
            secondLine,
            HmiTheme.TextSecondary,
            TextFormatFlags.Left);
    }

    private static void DrawDivider(Graphics graphics, int top, int width)
    {
        using var pen = new Pen(HmiTheme.GaugeTrack);
        graphics.DrawLine(pen, ContentPadding, top, ContentPadding + width, top);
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
