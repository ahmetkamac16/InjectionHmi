using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Shell;

/// <summary>
/// Makinelere ait olmayan hat seviyesindeki ekipman (şimdilik merkezi kurutucu).
/// </summary>
internal sealed class LinePanel : Panel
{
    private const int PanelPadding = 10;
    private const int TitleHeight = 26;

    private readonly ContextGauge _dryerDewPointGauge = new() { Dock = DockStyle.Top };

    public LinePanel()
    {
        BackColor = HmiTheme.Surface;
        Padding = new Padding(PanelPadding);
        Size = new Size(MachineTile.TileWidth, TitleHeight + _dryerDewPointGauge.Height + (2 * PanelPadding));

        var title = new Label
        {
            Text = UiText.LinePanelTitle,
            Font = HmiTheme.CaptionBoldFont,
            ForeColor = HmiTheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = TitleHeight,
        };

        // Dock sırası: sonra eklenen önce yerleşir; başlık en üstte kalsın diye en son eklenir.
        Controls.Add(_dryerDewPointGauge);
        Controls.Add(title);
    }

    public void ShowLine(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        _dryerDewPointGauge.ShowTag(snapshot.FindTag(machineId: null, LineTagNames.DryerDewPoint));
    }
}
