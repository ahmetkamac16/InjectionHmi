using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Tek bir tag'i hedef ve sınırlarıyla gösteren kontrol (örn. "61,8 °C" ve 55–65 bandı).
/// </summary>
internal sealed class ContextGauge : CardControl
{
    private const int InnerPadding = 10;

    private TagSnapshot? _tag;

    public ContextGauge()
    {
        Height = GaugeRenderer.Height + (2 * InnerPadding) + HmiTheme.ShadowOffset;
    }

    public void ShowTag(TagSnapshot? tag)
    {
        if (Equals(_tag, tag))
        {
            return;
        }

        _tag = tag;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Rectangle content = Rectangle.Inflate(HmiDrawing.GetCardBounds(ClientRectangle), -InnerPadding, -InnerPadding);
        GaugeRenderer.Draw(e.Graphics, content, _tag);
    }
}
