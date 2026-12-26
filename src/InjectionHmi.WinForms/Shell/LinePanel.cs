using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Shell;

/// <summary>
/// Hat seviyesindeki bilgiler (tek kart): hattın vardiya OEE'si ve makinelere ait olmayan
/// ekipman (merkezi kurutucu).
/// </summary>
internal sealed class LinePanel : CardPanel
{
    private readonly KpiPanel _lineKpiPanel = new() { Dock = DockStyle.Top, ShowCard = false };
    private readonly Panel _divider = new() { Dock = DockStyle.Top, Height = 1, BackColor = HmiTheme.GaugeTrack };
    private readonly Panel _spacer = new() { Dock = DockStyle.Top, Height = HmiTheme.SpacingSmall };
    private readonly ContextGauge _dryerDewPointGauge = new() { Dock = DockStyle.Top, ShowCard = false };

    public LinePanel()
    {
        Title = UiText.LinePanelTitle;
        Size = new Size(
            MachineTile.TileWidth,
            Padding.Vertical + KpiPanel.PanelHeight + _divider.Height + _spacer.Height + _dryerDewPointGauge.Height);

        // Dock sırası: sonra eklenen önce (en üstte) yerleşir.
        // Yukarıdan aşağı: hat OEE'si, ayırıcı çizgi, boşluk, kurutucu.
        Controls.Add(_dryerDewPointGauge);
        Controls.Add(_spacer);
        Controls.Add(_divider);
        Controls.Add(_lineKpiPanel);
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
