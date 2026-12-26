using System.ComponentModel;
using System.Drawing.Drawing2D;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Yuvarlak köşeli düğme. Üzerine gelince ve basılınca gri tonuyla geri bildirim verir; seçili
/// hâli koyu gri zemindir (renk alarmlara ayrılmıştır). Dokunmatik ekranda büyük boyutla,
/// araç çubuklarında <see cref="CreateCompact"/> ile küçük boyutla kullanılır.
/// </summary>
internal sealed class HmiButton : Control
{
    public const int TouchHeight = 56;
    public const int CompactHeight = 32;

    private bool _isSelected;
    private bool _isHovered;
    private bool _isPressed;

    public HmiButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor
            | ControlStyles.Selectable
            | ControlStyles.StandardClick,
            true);

        BackColor = Color.Transparent;
        Font = HmiTheme.StationButtonFont;
        MinimumSize = new Size(0, TouchHeight);
        Margin = new Padding(4);
        Dock = DockStyle.Fill;
        Cursor = Cursors.Hand;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            _isSelected = value;
            Invalidate();
        }
    }

    /// <summary>Araç çubukları için küçük düğme (sabit genişlik, normal yazı).</summary>
    public static HmiButton CreateCompact(string text, int width) =>
        new()
        {
            Text = text,
            Font = HmiTheme.CaptionBoldFont,
            MinimumSize = new Size(0, CompactHeight),
            Size = new Size(width, CompactHeight),
            Dock = DockStyle.None,
            Margin = new Padding(0, 0, HmiTheme.SpacingSmall, 0),
        };

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _isHovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _isHovered = false;
        _isPressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (e?.Button == MouseButtons.Left)
        {
            _isPressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _isPressed = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var bounds = new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F);
        Color fill = GetFillColor();
        Color text = !Enabled ? HmiTheme.TextMuted : _isSelected ? HmiTheme.SelectedText : HmiTheme.TextPrimary;

        using (GraphicsPath path = HmiDrawing.CreateRoundedRectangle(bounds, HmiTheme.CornerRadius))
        using (var fillBrush = new SolidBrush(fill))
        using (var borderPen = new Pen(_isSelected ? HmiTheme.SelectedSurface : HmiTheme.Border))
        {
            graphics.FillPath(fillBrush, path);
            graphics.DrawPath(borderPen, path);
        }

        TextRenderer.DrawText(
            graphics,
            Text,
            Font,
            Rectangle.Inflate(ClientRectangle, -HmiTheme.SpacingSmall, 0),
            text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
    }

    private Color GetFillColor()
    {
        if (_isSelected)
        {
            return HmiTheme.SelectedSurface;
        }

        if (!Enabled)
        {
            return HmiTheme.SurfaceAlternate;
        }

        if (_isPressed)
        {
            return HmiTheme.ButtonPressed;
        }

        return _isHovered ? HmiTheme.ButtonHover : HmiTheme.ButtonSurface;
    }
}
