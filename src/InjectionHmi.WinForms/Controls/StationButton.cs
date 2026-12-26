using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Operatör istasyonu için dokunmatik ekrana uygun büyük düğme. Seçili hâli renk yerine
/// koyu gri zeminle gösterilir.
/// </summary>
internal sealed class StationButton : Button
{
    public const int MinimumButtonHeight = 56;

    private bool _isSelected;

    public StationButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderColor = HmiTheme.Border;
        Font = HmiTheme.StationButtonFont;
        MinimumSize = new Size(0, MinimumButtonHeight);
        Margin = new Padding(4);
        Dock = DockStyle.Fill;
        UseVisualStyleBackColor = false;
        ApplyColors();
    }

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            _isSelected = value;
            ApplyColors();
        }
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        ApplyColors();
    }

    private void ApplyColors()
    {
        BackColor = _isSelected ? HmiTheme.SelectedSurface : HmiTheme.Surface;
        ForeColor = !Enabled ? HmiTheme.TextMuted : _isSelected ? HmiTheme.SelectedText : HmiTheme.TextPrimary;
    }
}
