using System.Drawing.Drawing2D;
using InjectionHmi.Core.Machines;

namespace InjectionHmi.WinForms.Theme;

/// <summary>
/// Ortak çizimler: yuvarlak köşeli kart, ilerleme çubuğu, makine durum simgesi ve durum noktası.
/// Simgeler şekille ayırt edilir ve gri çizilir; durum rengi kullanılmaz (ISA-101).
/// </summary>
internal static class HmiDrawing
{
    private const float IconStrokeWidth = 2F;

    public static GraphicsPath CreateRoundedRectangle(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));

        if (diameter <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Kartın gölge hariç alanı (gölge sağ alta düşer).</summary>
    public static Rectangle GetCardBounds(Rectangle clientBounds) =>
        new(
            clientBounds.Left,
            clientBounds.Top,
            Math.Max(0, clientBounds.Width - HmiTheme.ShadowOffset - 1),
            Math.Max(0, clientBounds.Height - HmiTheme.ShadowOffset - 1));

    /// <summary>Hafif gölgeli, yuvarlak köşeli kart zemini çizer.</summary>
    public static void DrawCard(Graphics graphics, Rectangle clientBounds, Color borderColor, float borderWidth)
    {
        ArgumentNullException.ThrowIfNull(graphics);

        Rectangle card = GetCardBounds(clientBounds);

        if (card.Width <= 0 || card.Height <= 0)
        {
            return;
        }

        SmoothingMode previousMode = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        RectangleF shadowBounds = card;
        shadowBounds.Offset(HmiTheme.ShadowOffset, HmiTheme.ShadowOffset);

        using (GraphicsPath shadowPath = CreateRoundedRectangle(shadowBounds, HmiTheme.CornerRadius))
        using (var shadowBrush = new SolidBrush(HmiTheme.CardShadow))
        {
            graphics.FillPath(shadowBrush, shadowPath);
        }

        // Kalın kenarlık içeri doğru çizilsin diye dikdörtgen kalınlığın yarısı kadar daraltılır.
        RectangleF cardBounds = card;
        cardBounds.Inflate(-borderWidth / 2, -borderWidth / 2);

        using (GraphicsPath cardPath = CreateRoundedRectangle(cardBounds, HmiTheme.CornerRadius))
        using (var fillBrush = new SolidBrush(HmiTheme.Surface))
        using (var borderPen = new Pen(borderColor, borderWidth))
        {
            graphics.FillPath(fillBrush, cardPath);
            graphics.DrawPath(borderPen, cardPath);
        }

        graphics.SmoothingMode = previousMode;
    }

    /// <summary>Yuvarlak uçlu yatay ilerleme çubuğu (0..1).</summary>
    public static void DrawProgressBar(Graphics graphics, Rectangle bar, double ratio)
    {
        ArgumentNullException.ThrowIfNull(graphics);

        if (bar.Width <= 0 || bar.Height <= 0)
        {
            return;
        }

        SmoothingMode previousMode = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float radius = bar.Height / 2F;

        using (GraphicsPath trackPath = CreateRoundedRectangle(bar, radius))
        using (var trackBrush = new SolidBrush(HmiTheme.GaugeTrack))
        {
            graphics.FillPath(trackBrush, trackPath);
        }

        float fillWidth = (float)(bar.Width * Math.Clamp(ratio, 0, 1));

        if (fillWidth >= 1)
        {
            var fillBounds = new RectangleF(bar.Left, bar.Top, Math.Max(fillWidth, bar.Height), bar.Height);

            using GraphicsPath fillPath = CreateRoundedRectangle(fillBounds, radius);
            using var fillBrush = new SolidBrush(HmiTheme.GaugeTarget);
            graphics.FillPath(fillBrush, fillPath);
        }

        graphics.SmoothingMode = previousMode;
    }

    /// <summary>
    /// Makine durum simgesi: çalışıyor ▶, boşta ❚❚, ayar (anahtar yerine dişli benzeri halka),
    /// arıza (çarpılı daire), bilinmiyor (soru işareti). Hepsi tek renk; ayrım şekilledir.
    /// </summary>
    public static void DrawStateIcon(Graphics graphics, MachineState state, Rectangle bounds, Color color)
    {
        ArgumentNullException.ThrowIfNull(graphics);

        SmoothingMode previousMode = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        float size = Math.Min(bounds.Width, bounds.Height);
        var box = new RectangleF(
            bounds.Left + ((bounds.Width - size) / 2),
            bounds.Top + ((bounds.Height - size) / 2),
            size,
            size);

        using var brush = new SolidBrush(color);
        using var pen = new Pen(color, IconStrokeWidth);

        switch (state)
        {
            case MachineState.Running:
                graphics.FillPolygon(brush, new PointF[]
                {
                    new(box.Left + (size * 0.22F), box.Top + (size * 0.12F)),
                    new(box.Right - (size * 0.12F), box.Top + (size / 2)),
                    new(box.Left + (size * 0.22F), box.Bottom - (size * 0.12F)),
                });
                break;

            case MachineState.Idle:
                float barWidth = size * 0.24F;
                graphics.FillRectangle(brush, box.Left + (size * 0.18F), box.Top + (size * 0.14F), barWidth, size * 0.72F);
                graphics.FillRectangle(brush, box.Right - (size * 0.18F) - barWidth, box.Top + (size * 0.14F), barWidth, size * 0.72F);
                break;

            case MachineState.Setup:
                DrawGear(graphics, pen, brush, box);
                break;

            case MachineState.Fault:
                RectangleF circle = RectangleF.Inflate(box, -IconStrokeWidth, -IconStrokeWidth);
                graphics.DrawEllipse(pen, circle);
                float inset = size * 0.32F;
                graphics.DrawLine(pen, box.Left + inset, box.Top + inset, box.Right - inset, box.Bottom - inset);
                graphics.DrawLine(pen, box.Right - inset, box.Top + inset, box.Left + inset, box.Bottom - inset);
                break;

            default:
                graphics.DrawEllipse(pen, RectangleF.Inflate(box, -IconStrokeWidth, -IconStrokeWidth));
                TextRenderer.DrawText(
                    graphics,
                    "?",
                    HmiTheme.CaptionBoldFont,
                    Rectangle.Round(box),
                    color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                break;
        }

        graphics.SmoothingMode = previousMode;
    }

    /// <summary>Durum çubuğu için küçük dolu nokta (bağlantı göstergesi).</summary>
    public static Bitmap CreateStatusDot(Color color, int size)
    {
        var bitmap = new Bitmap(size, size);

        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using var brush = new SolidBrush(color);
        graphics.FillEllipse(brush, 1, 1, size - 3, size - 3);
        return bitmap;
    }

    private static void DrawGear(Graphics graphics, Pen pen, Brush brush, RectangleF box)
    {
        const int toothCount = 8;
        float size = box.Width;
        var center = new PointF(box.Left + (size / 2), box.Top + (size / 2));
        float outerRadius = size * 0.46F;
        float ringRadius = size * 0.32F;

        for (int tooth = 0; tooth < toothCount; tooth++)
        {
            double angle = tooth * Math.PI * 2 / toothCount;
            var start = new PointF(
                center.X + (float)(Math.Cos(angle) * ringRadius),
                center.Y + (float)(Math.Sin(angle) * ringRadius));
            var end = new PointF(
                center.X + (float)(Math.Cos(angle) * outerRadius),
                center.Y + (float)(Math.Sin(angle) * outerRadius));
            graphics.DrawLine(pen, start, end);
        }

        graphics.DrawEllipse(pen, center.X - ringRadius, center.Y - ringRadius, ringRadius * 2, ringRadius * 2);
        float hubRadius = size * 0.1F;
        graphics.FillEllipse(brush, center.X - hubRadius, center.Y - hubRadius, hubRadius * 2, hubRadius * 2);
    }
}
