using System.ComponentModel;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Kendi içeriğini çizen kontrollerin ortak tabanı: zemini yuvarlak köşeli, hafif gölgeli bir
/// karttır. Kartın dışı arka planı gösterir (şeffaf). Başka bir kartın içinde kullanılırken
/// <see cref="ShowCard"/> kapatılır; içerik doğrudan dış kartın üzerine çizilir.
/// </summary>
internal abstract class CardControl : Control
{
    private bool _showCard = true;

    protected CardControl()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);

        BackColor = Color.Transparent;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowCard
    {
        get => _showCard;
        set
        {
            _showCard = value;
            Invalidate();
        }
    }

    /// <summary>Kenarlık rengi; alt sınıflar anormal ya da alarm durumunda değiştirebilir.</summary>
    protected virtual Color CardBorderColor => HmiTheme.Border;

    protected virtual float CardBorderWidth => 1F;

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        ArgumentNullException.ThrowIfNull(pevent);
        base.OnPaintBackground(pevent);

        if (_showCard)
        {
            HmiDrawing.DrawCard(pevent.Graphics, ClientRectangle, CardBorderColor, CardBorderWidth);
        }
    }
}
