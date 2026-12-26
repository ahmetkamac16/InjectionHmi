using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Operatör istasyonunda tek bir büyük değer: başlık, değer ve altında kısa açıklama.
/// Anormal değer (örn. çevrim süresi idealin çok üstünde) mor gösterilir.
/// </summary>
internal sealed class StationValueTile : CardControl
{
    private const int InnerPadding = 12;
    private const int CaptionHeight = 20;
    private const int DetailHeight = 20;

    private string _caption = string.Empty;
    private string _value = string.Empty;
    private string _detail = string.Empty;
    private bool _isAbnormal;

    public StationValueTile()
    {
    }

    public void ShowValue(string caption, string value, string detail, bool isAbnormal = false)
    {
        _caption = caption;
        _value = value;
        _detail = detail;
        _isAbnormal = isAbnormal;
        Invalidate();
    }

    protected override Color CardBorderColor => _isAbnormal ? HmiTheme.Abnormal : HmiTheme.Border;

    protected override float CardBorderWidth => _isAbnormal ? 2F : 1F;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        int width = Width - (2 * InnerPadding) - HmiTheme.ShadowOffset;
        int valueHeight = Math.Max(0, Height - (2 * InnerPadding) - HmiTheme.ShadowOffset - CaptionHeight - DetailHeight);

        DrawText(graphics, _caption, HmiTheme.CaptionBoldFont, new Rectangle(InnerPadding, InnerPadding, width, CaptionHeight), HmiTheme.TextSecondary);
        DrawText(graphics, _value, HmiTheme.StationValueFont, new Rectangle(InnerPadding, InnerPadding + CaptionHeight, width, valueHeight), _isAbnormal ? HmiTheme.Abnormal : HmiTheme.TextPrimary);
        DrawText(graphics, _detail, HmiTheme.CaptionFont, new Rectangle(InnerPadding, InnerPadding + CaptionHeight + valueHeight, width, DetailHeight), HmiTheme.TextSecondary);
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
