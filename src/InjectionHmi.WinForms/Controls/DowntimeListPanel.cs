using InjectionHmi.Core.Downtime;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Makinenin son duruşları: zaman aralığı, süre ve sebep. Sebebi girilmemiş duruşlar
/// mor (anormal, alarm değil) gösterilir.
/// </summary>
internal sealed class DowntimeListPanel : CardControl
{
    public const int PanelHeight = 158;

    private const int InnerPadding = 10;
    private const int TitleHeight = 26;
    private const int RowHeight = 20;
    private const int TimeColumnWidth = 96;
    private const int DurationColumnWidth = 64;

    private IReadOnlyList<DowntimeSummary> _downtimes = [];
    private DateTime _nowUtc;

    public DowntimeListPanel()
    {
        Height = PanelHeight;
    }

    public void ShowDowntimes(IReadOnlyList<DowntimeSummary> downtimes, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(downtimes);

        _downtimes = downtimes;
        _nowUtc = nowUtc;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        int left = InnerPadding;
        int width = Width - (2 * InnerPadding) - HmiTheme.ShadowOffset;
        int top = InnerPadding;

        DrawText(graphics, UiText.RecentDowntimesTitle, HmiTheme.CardTitleFont, new Rectangle(left, top, width, TitleHeight), HmiTheme.TextPrimary);
        top += TitleHeight;

        if (_downtimes.Count == 0)
        {
            DrawText(graphics, UiText.NoDowntimes, HmiTheme.CaptionFont, new Rectangle(left, top, width, RowHeight), HmiTheme.TextMuted);
        }

        int rowIndex = 0;

        foreach (DowntimeSummary downtime in _downtimes)
        {
            if (top + RowHeight > Height - InnerPadding - HmiTheme.ShadowOffset)
            {
                break;
            }

            var rowBounds = new Rectangle(left, top, width, RowHeight);

            if (rowIndex % 2 == 1)
            {
                using var rowBrush = new SolidBrush(HmiTheme.SurfaceAlternate);
                graphics.FillRectangle(rowBrush, rowBounds);
            }

            DrawRow(graphics, downtime, rowBounds with { X = rowBounds.X + 4, Width = rowBounds.Width - 8 });
            top += RowHeight;
            rowIndex++;
        }
    }

    private void DrawRow(Graphics graphics, DowntimeSummary downtime, Rectangle bounds)
    {
        string timeRange = UiText.TimeRange(
            ValueFormatter.FormatShortLocalTime(downtime.StartedAt),
            downtime.EndedAt is { } endedAt ? ValueFormatter.FormatShortLocalTime(endedAt) : null);

        DrawText(graphics, timeRange, HmiTheme.CaptionFont, bounds with { Width = TimeColumnWidth }, HmiTheme.TextPrimary);

        var durationBounds = new Rectangle(bounds.Left + TimeColumnWidth, bounds.Top, DurationColumnWidth, bounds.Height);
        DrawText(graphics, UiText.DescribeDuration(downtime.GetDuration(_nowUtc)), HmiTheme.CaptionFont, durationBounds, HmiTheme.TextSecondary);

        int reasonLeft = durationBounds.Right;
        var reasonBounds = new Rectangle(reasonLeft, bounds.Top, Math.Max(0, bounds.Right - reasonLeft), bounds.Height);

        if (downtime.ReasonName is { } reasonName)
        {
            DrawText(
                graphics,
                UiText.DescribeDowntimeReason(reasonName, downtime.Category == DowntimeCategory.Planned),
                HmiTheme.CaptionFont,
                reasonBounds,
                HmiTheme.TextPrimary);
        }
        else
        {
            DrawText(graphics, UiText.NoDowntimeReason, HmiTheme.CaptionBoldFont, reasonBounds, HmiTheme.Abnormal);
        }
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
