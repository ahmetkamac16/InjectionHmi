using System.Drawing.Drawing2D;
using System.Globalization;
using InjectionHmi.Core.Alarms;

namespace InjectionHmi.WinForms.Theme;

/// <summary>
/// Alarm önceliği simgesi. Renk tek ipucu değildir: her önceliğin kendi şekli ve numarası vardır
/// (Yüksek: kare "1", Orta: üçgen "2", Düşük: ters üçgen "3").
/// </summary>
internal static class AlarmIndicatorRenderer
{
    private const float UnacknowledgedBorderWidth = 2.5F;
    private const float AcknowledgedBorderWidth = 1F;

    public static void Draw(Graphics graphics, Rectangle bounds, AlarmPriority priority, bool isUnacknowledged)
    {
        ArgumentNullException.ThrowIfNull(graphics);

        PointF[] shape = CreateShape(bounds, priority);

        SmoothingMode previousMode = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var fill = new SolidBrush(HmiTheme.ForPriority(priority)))
        using (var border = new Pen(
            HmiTheme.AlarmSymbolText,
            isUnacknowledged ? UnacknowledgedBorderWidth : AcknowledgedBorderWidth))
        {
            graphics.FillPolygon(fill, shape);
            graphics.DrawPolygon(border, shape);
        }

        graphics.SmoothingMode = previousMode;

        string number = ((int)(AlarmPriority.High - priority) + 1).ToString(CultureInfo.InvariantCulture);
        Rectangle textBounds = priority == AlarmPriority.Medium
            ? bounds with { Y = bounds.Y + (bounds.Height / 6) }
            : priority == AlarmPriority.Low
                ? bounds with { Y = bounds.Y - (bounds.Height / 6) }
                : bounds;

        TextRenderer.DrawText(
            graphics,
            number,
            HmiTheme.SmallFont,
            textBounds,
            HmiTheme.AlarmSymbolText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private static PointF[] CreateShape(Rectangle bounds, AlarmPriority priority)
    {
        float left = bounds.Left + 1;
        float top = bounds.Top + 1;
        float right = bounds.Right - 2;
        float bottom = bounds.Bottom - 2;
        float centerX = (left + right) / 2;

        return priority switch
        {
            AlarmPriority.High => [new(left, top), new(right, top), new(right, bottom), new(left, bottom)],
            AlarmPriority.Medium => [new(centerX, top), new(right, bottom), new(left, bottom)],
            _ => [new(left, top), new(right, top), new(centerX, bottom)],
        };
    }
}
