using System.ComponentModel;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Başka kontrolleri gruplayan kart: isteğe bağlı başlık, yuvarlak köşe ve hafif gölge.
/// İçerik Padding içinde kalır; böylece alt kontroller köşeleri örtmez.
/// </summary>
internal class CardPanel : Panel
{
    private string? _title;

    public CardPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);

        BackColor = Color.Transparent;
        UpdatePadding();
    }

    /// <summary>Kartın üst kısmında gösterilen başlık; null ise başlık alanı ayrılmaz.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Title
    {
        get => _title;
        set
        {
            _title = value;
            UpdatePadding();
            Invalidate();
        }
    }

    /// <summary>Başlığın sağında gösterilen kısa ek bilgi (ör. kayıt sayısı).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? TitleDetail { get; set; }

    /// <summary>Kenarlık rengi ve kalınlığı; anormal durumu vurgulamak için değiştirilebilir.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = HmiTheme.Border;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float BorderWidth { get; set; } = 1F;

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        ArgumentNullException.ThrowIfNull(pevent);
        base.OnPaintBackground(pevent);

        HmiDrawing.DrawCard(pevent.Graphics, ClientRectangle, BorderColor, BorderWidth);

        if (_title is null)
        {
            return;
        }

        var titleBounds = new Rectangle(
            HmiTheme.Spacing + 2,
            HmiTheme.SpacingSmall,
            Width - (2 * HmiTheme.Spacing) - HmiTheme.ShadowOffset - 4,
            HmiTheme.CardTitleHeight - HmiTheme.SpacingSmall);

        TextRenderer.DrawText(
            pevent.Graphics,
            _title,
            HmiTheme.CardTitleFont,
            titleBounds,
            HmiTheme.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        if (TitleDetail is { } detail)
        {
            TextRenderer.DrawText(
                pevent.Graphics,
                detail,
                HmiTheme.CaptionFont,
                titleBounds,
                HmiTheme.TextSecondary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }

    private void UpdatePadding()
    {
        int top = _title is null ? HmiTheme.Spacing : HmiTheme.CardTitleHeight + HmiTheme.SpacingSmall;
        Padding = new Padding(
            HmiTheme.Spacing,
            top,
            HmiTheme.Spacing + HmiTheme.ShadowOffset,
            HmiTheme.Spacing + HmiTheme.ShadowOffset);
    }
}
