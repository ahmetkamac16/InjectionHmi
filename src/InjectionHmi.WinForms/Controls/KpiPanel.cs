using InjectionHmi.Core.Kpi;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Vardiya OEE paneli: OEE, kullanılabilirlik, performans ve kalite çubukları ile adetler.
/// ISA-101 gereği çubuklar gridir; KPI'lar alarm değildir. OEE çubuğu da diğerleriyle aynı gridir.
/// </summary>
internal sealed class KpiPanel : CardControl
{
    public const int PanelHeight = 150;

    private const int InnerPadding = 10;
    private const int TitleHeight = 26;
    private const int RowHeight = 20;
    private const int LabelWidth = 120;
    private const int PercentWidth = 60;
    private const int BarHeight = 8;

    private string _title = UiText.KpiLoading;
    private OeeResult? _oee;

    public KpiPanel()
    {
        Height = PanelHeight;
    }

    public void ShowKpi(string title, OeeResult? oee)
    {
        ArgumentNullException.ThrowIfNull(title);

        _title = title;
        _oee = oee;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        int left = InnerPadding;
        int width = Width - (2 * InnerPadding) - HmiTheme.ShadowOffset;
        int top = InnerPadding;

        DrawText(graphics, _title, HmiTheme.CardTitleFont, new Rectangle(left, top, width, TitleHeight), HmiTheme.TextPrimary, TextFormatFlags.Left);
        top += TitleHeight;

        if (_oee is not null)
        {
            DrawRow(graphics, UiText.KpiOee, _oee.Oee, new Rectangle(left, top, width, RowHeight), isPrimary: true);
            DrawRow(graphics, UiText.KpiAvailability, _oee.Availability, new Rectangle(left, top + RowHeight, width, RowHeight), isPrimary: false);
            DrawRow(graphics, UiText.KpiPerformance, _oee.Performance, new Rectangle(left, top + (2 * RowHeight), width, RowHeight), isPrimary: false);
            DrawRow(graphics, UiText.KpiQuality, _oee.Quality, new Rectangle(left, top + (3 * RowHeight), width, RowHeight), isPrimary: false);

            string counts = UiText.ShiftProductionCounts(
                ValueFormatter.FormatCount(_oee.TotalCount),
                ValueFormatter.FormatCount(_oee.GoodCount),
                ValueFormatter.FormatCount(_oee.ScrapCount));
            DrawText(graphics, counts, HmiTheme.SmallFont, new Rectangle(left, top + (4 * RowHeight), width, RowHeight), HmiTheme.TextSecondary, TextFormatFlags.Left);
        }
    }

    private static void DrawRow(Graphics graphics, string label, double ratio, Rectangle bounds, bool isPrimary)
    {
        Font font = isPrimary ? HmiTheme.CaptionBoldFont : HmiTheme.CaptionFont;

        DrawText(graphics, label, font, bounds with { Width = LabelWidth }, HmiTheme.TextSecondary, TextFormatFlags.Left);

        var bar = new Rectangle(
            bounds.Left + LabelWidth,
            bounds.Top + ((bounds.Height - BarHeight) / 2),
            Math.Max(0, bounds.Width - LabelWidth - PercentWidth),
            BarHeight);

        HmiDrawing.DrawProgressBar(graphics, bar, ratio);

        var percentBounds = new Rectangle(bounds.Right - PercentWidth, bounds.Top, PercentWidth, bounds.Height);
        DrawText(graphics, ValueFormatter.FormatPercent(ratio), font, percentBounds, HmiTheme.TextPrimary, TextFormatFlags.Right);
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
