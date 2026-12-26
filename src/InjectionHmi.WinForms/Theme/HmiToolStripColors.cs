namespace InjectionHmi.WinForms.Theme;

/// <summary>
/// Menü ve durum çubuğu renkleri: Windows'un mavi vurguları yerine tema grileri.
/// </summary>
internal sealed class HmiToolStripColors : ProfessionalColorTable
{
    public override Color MenuStripGradientBegin => HmiTheme.Surface;

    public override Color MenuStripGradientEnd => HmiTheme.Surface;

    public override Color MenuItemSelected => HmiTheme.ButtonHover;

    public override Color MenuItemSelectedGradientBegin => HmiTheme.ButtonHover;

    public override Color MenuItemSelectedGradientEnd => HmiTheme.ButtonHover;

    public override Color MenuItemPressedGradientBegin => HmiTheme.ButtonPressed;

    public override Color MenuItemPressedGradientMiddle => HmiTheme.ButtonPressed;

    public override Color MenuItemPressedGradientEnd => HmiTheme.ButtonPressed;

    public override Color MenuItemBorder => HmiTheme.Border;

    public override Color MenuBorder => HmiTheme.Border;

    public override Color ToolStripDropDownBackground => HmiTheme.Surface;

    public override Color ImageMarginGradientBegin => HmiTheme.Surface;

    public override Color ImageMarginGradientMiddle => HmiTheme.Surface;

    public override Color ImageMarginGradientEnd => HmiTheme.Surface;

    public override Color CheckBackground => HmiTheme.ButtonPressed;

    public override Color CheckSelectedBackground => HmiTheme.ButtonPressed;

    public override Color CheckPressedBackground => HmiTheme.ButtonPressed;

    public override Color SeparatorDark => HmiTheme.Border;

    public override Color SeparatorLight => HmiTheme.Surface;

    public override Color StatusStripGradientBegin => HmiTheme.Surface;

    public override Color StatusStripGradientEnd => HmiTheme.Surface;
}
