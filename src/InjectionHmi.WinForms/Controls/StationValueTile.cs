using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Operatör istasyonunda tek bir büyük değer: başlık, değer ve altında kısa açıklama.
/// Anormal değer (örn. çevrim süresi idealin çok üstünde) mor gösterilir.
/// </summary>
internal sealed class StationValueTile : Control
{
    private const int InnerPadding = 10;
    private const int CaptionHeight = 20;
    private const int DetailHeight = 20;

    private string _caption = string.Empty;
    private string _value = string.Empty;
    private string _detail = string.Empty;
    private bool _isAbnormal;

    public StationValueTile()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        BackColor = HmiTheme.Surface;
    }

    public void ShowValue(string caption, string value, string detail, bool isAbnormal = false)
    {
        _caption = caption;
        _value = value;
        _detail = detail;
        _isAbnormal = isAbnormal;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        int width = Width - (2 * InnerPadding);
        int valueHeight = Math.Max(0, Height - (2 * InnerPadding) - CaptionHeight - DetailHeight);

        DrawText(graphics, _caption, HmiTheme.CaptionBoldFont, new Rectangle(InnerPadding, InnerPadding, width, CaptionHeight), HmiTheme.TextSecondary);
        DrawText(graphics, _value, HmiTheme.StationValueFont, new Rectangle(InnerPadding, InnerPadding + CaptionHeight, width, valueHeight), _isAbnormal ? HmiTheme.Abnormal : HmiTheme.TextPrimary);
        DrawText(graphics, _detail, HmiTheme.CaptionFont, new Rectangle(InnerPadding, InnerPadding + CaptionHeight + valueHeight, width, DetailHeight), HmiTheme.TextSecondary);

        using var borderPen = new Pen(_isAbnormal ? HmiTheme.Abnormal : HmiTheme.Border, _isAbnormal ? 2 : 1);
        graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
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
