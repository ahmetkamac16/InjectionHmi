using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// "Sayı yerine bağlam" göstergesi: başlık ve değer, altında normal bandı, hedef çizgisi ve
/// değer işaretçisi olan yatay ölçek, en altta sınır aralığı. ContextGauge ve MachineTile
/// aynı çizimi kullanır.
/// </summary>
internal static class GaugeRenderer
{
    public const int Height = 54;

    private const int HeaderHeight = 22;
    private const int BarTop = 25;
    private const int BarHeight = 8;
    private const int PointerHalfWidth = 5;
    private const int PointerHeight = 7;
    private const int FooterTop = 40;
    private const int FooterHeight = 14;
    private const int TargetMarkerOverhang = 3;
    private const double ScaleMarginRatio = 0.25;
    private const double MinimumSpanRatio = 0.1;

    public static void Draw(Graphics graphics, Rectangle bounds, TagSnapshot? tag)
    {
        ArgumentNullException.ThrowIfNull(graphics);

        if (tag is null)
        {
            DrawText(graphics, UiText.NoValue, HmiTheme.CaptionFont, bounds, HmiTheme.TextMuted, TextFormatFlags.Left);
            return;
        }

        LimitStatus? status = tag.GetLimitStatus();
        bool isAbnormal = status is LimitStatus.AboveHigh or LimitStatus.BelowLow;
        bool isReliable = tag.Value is { IsGood: true };
        Color valueColor = !isReliable ? HmiTheme.TextMuted : isAbnormal ? HmiTheme.Abnormal : HmiTheme.TextPrimary;

        var header = new Rectangle(bounds.Left, bounds.Top, bounds.Width, HeaderHeight);
        DrawText(graphics, tag.Description, HmiTheme.CaptionFont, header, HmiTheme.TextSecondary, TextFormatFlags.Left);
        DrawText(graphics, ValueFormatter.FormatTagValue(tag), HmiTheme.ValueFont, header, valueColor, TextFormatFlags.Right);

        if (tag.Limits is null)
        {
            return;
        }

        var bar = new Rectangle(bounds.Left, bounds.Top + BarTop, bounds.Width, BarHeight);
        DrawScale(graphics, bar, tag.Limits, tag.Value?.Value, isReliable ? valueColor : HmiTheme.TextMuted);

        var footer = new Rectangle(bounds.Left, bounds.Top + FooterTop, bounds.Width, FooterHeight);
        string limitsText = ValueFormatter.FormatLimits(tag.Limits, ValueFormatter.GetDecimals(tag));
        DrawText(graphics, limitsText, HmiTheme.SmallFont, footer, HmiTheme.TextSecondary, TextFormatFlags.Left);

        if (isAbnormal)
        {
            string deviation = status == LimitStatus.AboveHigh ? UiText.AboveHighLimit : UiText.BelowLowLimit;
            DrawText(graphics, deviation, HmiTheme.SmallFont, footer, HmiTheme.Abnormal, TextFormatFlags.Right);
        }
    }

    private static void DrawScale(Graphics graphics, Rectangle bar, LimitRange limits, double? value, Color pointerColor)
    {
        (double minimum, double maximum) = GetScale(limits);

        using (var trackBrush = new SolidBrush(HmiTheme.GaugeTrack))
        {
            graphics.FillRectangle(trackBrush, bar);
        }

        float bandStart = ToX(limits.LowLimit ?? minimum, minimum, maximum, bar);
        float bandEnd = ToX(limits.HighLimit ?? maximum, minimum, maximum, bar);

        using (var bandBrush = new SolidBrush(HmiTheme.GaugeNormalBand))
        {
            graphics.FillRectangle(bandBrush, bandStart, bar.Top, bandEnd - bandStart, bar.Height);
        }

        float targetX = ToX(limits.Target, minimum, maximum, bar);

        using (var targetPen = new Pen(HmiTheme.GaugeTarget, 2))
        {
            graphics.DrawLine(
                targetPen,
                targetX,
                bar.Top - TargetMarkerOverhang,
                targetX,
                bar.Bottom + TargetMarkerOverhang);
        }

        if (value is null)
        {
            return;
        }

        float pointerX = ToX(value.Value, minimum, maximum, bar);
        PointF[] pointer =
        [
            new(pointerX, bar.Bottom + 1),
            new(pointerX - PointerHalfWidth, bar.Bottom + 1 + PointerHeight),
            new(pointerX + PointerHalfWidth, bar.Bottom + 1 + PointerHeight),
        ];

        using var pointerBrush = new SolidBrush(pointerColor);
        graphics.FillPolygon(pointerBrush, pointer);
    }

    /// <summary>
    /// Ölçek, sınırların biraz dışına taşar ki sınır dışındaki değer de görünsün.
    /// Tek taraflı sınırda (örn. yalnızca üst sınır) aralık hedefe göre simetrik kabul edilir.
    /// </summary>
    private static (double Minimum, double Maximum) GetScale(LimitRange limits)
    {
        double low = limits.LowLimit ?? (2 * limits.Target) - (limits.HighLimit ?? limits.Target);
        double high = limits.HighLimit ?? (2 * limits.Target) - (limits.LowLimit ?? limits.Target);
        double span = high - low;

        if (span <= 0)
        {
            span = Math.Max(1, Math.Abs(limits.Target) * MinimumSpanRatio);
            low = limits.Target - (span / 2);
            high = limits.Target + (span / 2);
        }

        double margin = span * ScaleMarginRatio;
        return (low - margin, high + margin);
    }

    private static float ToX(double value, double minimum, double maximum, Rectangle bar)
    {
        double ratio = Math.Clamp((value - minimum) / (maximum - minimum), 0, 1);
        return bar.Left + (float)(ratio * bar.Width);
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
