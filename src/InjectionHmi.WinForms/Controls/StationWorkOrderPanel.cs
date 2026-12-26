using InjectionHmi.Core.WorkOrders;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Operatör istasyonunda aktif iş emri: büyük puntoyla iyi / plan adedi ve ilerleme.
/// </summary>
internal sealed class StationWorkOrderPanel : Control
{
    private const int InnerPadding = 14;
    private const int TitleHeight = 30;
    private const int LineHeight = 24;
    private const int ValueHeight = 52;
    private const int BarHeight = 18;

    private WorkOrderSummary? _activeOrder;
    private WorkOrderSummary? _nextOrder;
    private DateTime _nowUtc;
    private bool _isLoaded;

    public StationWorkOrderPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        BackColor = HmiTheme.Surface;
    }

    public void ShowLoading()
    {
        _isLoaded = false;
        _activeOrder = null;
        _nextOrder = null;
        Invalidate();
    }

    public void ShowStatus(MachineProductionStatus status, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(status);

        _isLoaded = true;
        _activeOrder = status.ActiveOrder;
        _nextOrder = status.NextOrder;
        _nowUtc = nowUtc;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        int left = InnerPadding;
        int width = Width - (2 * InnerPadding);
        int top = InnerPadding;

        using (var borderPen = new Pen(HmiTheme.Border))
        {
            graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
        }

        if (_activeOrder is not { } order)
        {
            string text = _isLoaded ? UiText.NoActiveWorkOrder : UiText.WorkOrderLoading;
            DrawText(graphics, text, HmiTheme.StationTitleFont, new Rectangle(left, top, width, TitleHeight), HmiTheme.TextSecondary);
            return;
        }

        DrawText(graphics, UiText.WorkOrderTitle(order.OrderNumber), HmiTheme.StationTitleFont, new Rectangle(left, top, width, TitleHeight), HmiTheme.TextPrimary);
        top += TitleHeight;

        DrawText(graphics, UiText.DescribeProduct(order.ProductCode, order.ProductName, order.Material), HmiTheme.StationTextFont, new Rectangle(left, top, width, LineHeight), HmiTheme.TextSecondary);
        top += LineHeight + 6;

        string quantity = UiText.GoodOfPlanned(
            ValueFormatter.FormatCount(order.GoodQuantity),
            ValueFormatter.FormatCount(order.PlannedQuantity));
        DrawText(graphics, quantity, HmiTheme.StationValueFont, new Rectangle(left, top, width, ValueHeight), HmiTheme.TextPrimary);
        DrawText(graphics, ValueFormatter.FormatPercent(order.Progress), HmiTheme.StationTitleFont, new Rectangle(left, top, width, ValueHeight), HmiTheme.TextPrimary, TextFormatFlags.Right);
        top += ValueHeight;

        var bar = new Rectangle(left, top, width, BarHeight);

        using (var trackBrush = new SolidBrush(HmiTheme.GaugeTrack))
        {
            graphics.FillRectangle(trackBrush, bar);
        }

        using (var fillBrush = new SolidBrush(HmiTheme.GaugeTarget))
        {
            graphics.FillRectangle(fillBrush, bar with { Width = (int)(bar.Width * order.Progress) });
        }

        top += BarHeight + 10;

        DrawText(
            graphics,
            UiText.StationOrderDetails(
                ValueFormatter.FormatCount(order.ScrapQuantity),
                ValueFormatter.FormatCount(order.RemainingQuantity),
                ValueFormatter.FormatShortLocalTime(order.EstimateFinishUtc(_nowUtc))),
            HmiTheme.StationTextFont,
            new Rectangle(left, top, width, LineHeight),
            HmiTheme.TextPrimary);
        top += LineHeight;

        if (_nextOrder is { } next)
        {
            DrawText(
                graphics,
                UiText.NextWorkOrder(next.OrderNumber, next.ProductName, ValueFormatter.FormatCount(next.PlannedQuantity)),
                HmiTheme.CaptionFont,
                new Rectangle(left, top, width, LineHeight),
                HmiTheme.TextSecondary);
        }
    }

    private static void DrawText(
        Graphics graphics,
        string text,
        Font font,
        Rectangle bounds,
        Color color,
        TextFormatFlags alignment = TextFormatFlags.Left)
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
