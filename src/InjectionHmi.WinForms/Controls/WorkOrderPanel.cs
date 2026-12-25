using InjectionHmi.Core.WorkOrders;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Aktif iş emri: ürün, ilerleme, adetler, tahmini bitiş ve sıradaki iş emri.
/// İlerleme çubuğu gridir; iş emri bilgisi alarm değildir.
/// </summary>
internal sealed class WorkOrderPanel : Control
{
    public const int PanelHeight = 128;

    private const int InnerPadding = 8;
    private const int LineHeight = 20;
    private const int BarHeight = 10;
    private const int PercentWidth = 60;

    private string _title = UiText.WorkOrderLoading;
    private WorkOrderSummary? _activeOrder;
    private WorkOrderSummary? _nextOrder;
    private DateTime _nowUtc;

    public WorkOrderPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        BackColor = HmiTheme.Surface;
        Height = PanelHeight;
    }

    public void ShowLoading()
    {
        _title = UiText.WorkOrderLoading;
        _activeOrder = null;
        _nextOrder = null;
        Invalidate();
    }

    public void ShowStatus(MachineProductionStatus status, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(status);

        _activeOrder = status.ActiveOrder;
        _nextOrder = status.NextOrder;
        _nowUtc = nowUtc;
        _title = _activeOrder is null ? UiText.NoActiveWorkOrder : UiText.WorkOrderTitle(_activeOrder.OrderNumber);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        int left = InnerPadding;
        int width = Width - (2 * InnerPadding);
        int top = InnerPadding;

        DrawText(graphics, _title, HmiTheme.CaptionBoldFont, new Rectangle(left, top, width, LineHeight), HmiTheme.TextPrimary);
        top += LineHeight;

        if (_activeOrder is { } order)
        {
            DrawText(
                graphics,
                UiText.DescribeProduct(order.ProductCode, order.ProductName, order.Material),
                HmiTheme.CaptionFont,
                new Rectangle(left, top, width, LineHeight),
                HmiTheme.TextPrimary);
            top += LineHeight;

            DrawProgress(graphics, order.Progress, new Rectangle(left, top, width, LineHeight));
            top += LineHeight;

            DrawText(
                graphics,
                UiText.WorkOrderQuantities(
                    ValueFormatter.FormatCount(order.GoodQuantity),
                    ValueFormatter.FormatCount(order.PlannedQuantity),
                    ValueFormatter.FormatCount(order.ScrapQuantity),
                    ValueFormatter.FormatCount(order.RemainingQuantity)),
                HmiTheme.CaptionFont,
                new Rectangle(left, top, width, LineHeight),
                HmiTheme.TextSecondary);
            top += LineHeight;

            DrawText(
                graphics,
                UiText.EstimatedFinish(ValueFormatter.FormatShortLocalTime(order.EstimateFinishUtc(_nowUtc))),
                HmiTheme.SmallFont,
                new Rectangle(left, top, width, LineHeight),
                HmiTheme.TextSecondary);
            top += LineHeight;
        }

        if (_nextOrder is { } next)
        {
            DrawText(
                graphics,
                UiText.NextWorkOrder(next.OrderNumber, next.ProductName, ValueFormatter.FormatCount(next.PlannedQuantity)),
                HmiTheme.SmallFont,
                new Rectangle(left, top, width, LineHeight),
                HmiTheme.TextSecondary);
        }

        using var borderPen = new Pen(HmiTheme.Border);
        graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
    }

    private static void DrawProgress(Graphics graphics, double progress, Rectangle bounds)
    {
        var bar = new Rectangle(
            bounds.Left,
            bounds.Top + ((bounds.Height - BarHeight) / 2),
            Math.Max(0, bounds.Width - PercentWidth),
            BarHeight);

        using (var trackBrush = new SolidBrush(HmiTheme.GaugeTrack))
        {
            graphics.FillRectangle(trackBrush, bar);
        }

        using (var fillBrush = new SolidBrush(HmiTheme.GaugeTarget))
        {
            graphics.FillRectangle(fillBrush, bar with { Width = (int)(bar.Width * Math.Clamp(progress, 0, 1)) });
        }

        var percentBounds = new Rectangle(bounds.Right - PercentWidth, bounds.Top, PercentWidth, bounds.Height);
        TextRenderer.DrawText(
            graphics,
            ValueFormatter.FormatPercent(progress),
            HmiTheme.CaptionBoldFont,
            percentBounds,
            HmiTheme.TextPrimary,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private static void DrawText(Graphics graphics, string text, Font font, Rectangle bounds, Color color)
    {
        TextRenderer.DrawText(
            graphics,
            text,
            font,
            bounds,
            color,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}
