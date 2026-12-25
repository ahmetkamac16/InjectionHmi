using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Shell;

/// <summary>
/// Hat seviyesindeki bilgiler: hattın vardiya OEE'si ve makinelere ait olmayan ekipman
/// (merkezi kurutucu).
/// </summary>
internal sealed class LinePanel : Panel
{
    private const int PanelPadding = 10;
    private const int TitleHeight = 26;
    private const int SectionSpacing = 8;

    private readonly KpiPanel _lineKpiPanel = new() { Dock = DockStyle.Top };
    private readonly Panel _spacer = new() { Dock = DockStyle.Top, Height = SectionSpacing };
    private readonly ContextGauge _dryerDewPointGauge = new() { Dock = DockStyle.Top };

    public LinePanel()
    {
        BackColor = HmiTheme.Surface;
        Padding = new Padding(PanelPadding);
        Size = new Size(
            MachineTile.TileWidth,
            TitleHeight + KpiPanel.PanelHeight + SectionSpacing + _dryerDewPointGauge.Height + (2 * PanelPadding));

        var title = new Label
        {
            Text = UiText.LinePanelTitle,
            Font = HmiTheme.CaptionBoldFont,
            ForeColor = HmiTheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = TitleHeight,
        };

        // Dock sırası: sonra eklenen önce (en üstte) yerleşir.
        // Yukarıdan aşağı: başlık, hat OEE'si, boşluk, kurutucu.
        Controls.Add(_dryerDewPointGauge);
        Controls.Add(_spacer);
        Controls.Add(_lineKpiPanel);
        Controls.Add(title);
    }

    public void ShowLine(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        _dryerDewPointGauge.ShowTag(snapshot.FindTag(machineId: null, LineTagNames.DryerDewPoint));
    }

    public void ShowKpi(ShiftKpiReport? report)
    {
        if (report is null)
        {
            _lineKpiPanel.ShowKpi(UiText.KpiLoading, oee: null);
            return;
        }

        _lineKpiPanel.ShowKpi(UiText.LineKpiTitle(UiText.DescribeShift(report.Period)), report.Line);
    }
}
