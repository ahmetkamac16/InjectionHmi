using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Tek bir tag'i hedef ve sınırlarıyla gösteren kontrol (örn. "61,8 °C" ve 55–65 bandı).
/// </summary>
internal sealed class ContextGauge : Control
{
    private const int InnerPadding = 8;

    private TagSnapshot? _tag;

    public ContextGauge()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        BackColor = HmiTheme.Surface;
        Height = GaugeRenderer.Height + (2 * InnerPadding);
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

        Rectangle content = Rectangle.Inflate(ClientRectangle, -InnerPadding, -InnerPadding);
        GaugeRenderer.Draw(e.Graphics, content, _tag);

        using var borderPen = new Pen(HmiTheme.Border);
        e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
    }
}
