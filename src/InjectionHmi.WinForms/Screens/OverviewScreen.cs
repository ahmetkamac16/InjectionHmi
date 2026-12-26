using System.ComponentModel;
using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.WorkOrders;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Presenters;
using InjectionHmi.WinForms.Shell;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Screens;

/// <summary>
/// Seviye 1 – Hat genel bakış: makine kartları (proses değerleri, iş emri ilerlemesi, vardiya OEE'si),
/// hattın vardiya OEE'si ve hat seviyesindeki ekipman. Bir makine kartına tıklanınca o makinenin
/// detay ekranı istenir.
/// </summary>
internal sealed class OverviewScreen : UserControl, IHmiScreen
{
    private const int ContentPadding = HmiTheme.Spacing;
    private const int TileMargin = HmiTheme.SpacingSmall;

    private readonly FlowLayoutPanel _tilePanel = new();
    private readonly LinePanel _linePanel = new();
    private readonly Dictionary<int, MachineTile> _machineTiles = [];
    private readonly ShiftKpiPresenter _kpiPresenter;
    private readonly ProductionStatusPresenter _productionPresenter;
    private readonly System.Windows.Forms.Timer _kpiTimer = new() { Interval = ShiftKpiPresenter.RefreshIntervalMilliseconds };

    private ShiftKpiReport? _kpiReport;
    private bool _isLoadingKpi;
    private bool _hasRequestedKpi;

    public OverviewScreen(ShiftKpiPresenter kpiPresenter, ProductionStatusPresenter productionPresenter)
    {
        ArgumentNullException.ThrowIfNull(kpiPresenter);
        ArgumentNullException.ThrowIfNull(productionPresenter);
        _kpiPresenter = kpiPresenter;
        _productionPresenter = productionPresenter;

        BackColor = HmiTheme.Background;

        _tilePanel.Dock = DockStyle.Fill;
        _tilePanel.AutoScroll = true;
        _tilePanel.Padding = new Padding(ContentPadding);
        _tilePanel.BackColor = HmiTheme.Background;

        _linePanel.Margin = new Padding(TileMargin);
        _tilePanel.Controls.Add(_linePanel);

        Controls.Add(_tilePanel);

        _linePanel.ShowKpi(report: null);
        _kpiTimer.Tick += async (_, _) => await ReloadKpiAsync();
        _kpiTimer.Start();
    }

    public event EventHandler<int>? MachineSelected;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control View => this;

    public void ShowSnapshot(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        _tilePanel.SuspendLayout();

        foreach (MachineSnapshot machine in snapshot.Machines)
        {
            if (!_machineTiles.TryGetValue(machine.Id, out MachineTile? tile))
            {
                tile = CreateTile(machine.Id);
                _machineTiles.Add(machine.Id, tile);

                // Makine kutuları hat panelinden önce gelsin.
                _tilePanel.Controls.Add(tile);
                _tilePanel.Controls.SetChildIndex(tile, _machineTiles.Count - 1);
            }

            tile.ShowMachine(machine, snapshot);
            tile.ShowKpi(_kpiReport?.FindMachine(machine.Id));
        }

        RemoveTilesOfDeletedMachines(snapshot);
        _linePanel.ShowLine(snapshot);

        _tilePanel.ResumeLayout();

        // İlk görüntüde vardiya OEE'si beklemeden yüklensin.
        if (!_hasRequestedKpi && snapshot.Machines.Count > 0)
        {
            _hasRequestedKpi = true;
            _ = ReloadKpiAsync();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _kpiTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    private async Task ReloadKpiAsync()
    {
        if (_isLoadingKpi)
        {
            return;
        }

        _isLoadingKpi = true;

        try
        {
            _kpiReport = await _kpiPresenter.LoadAsync(shiftOffset: 0, CancellationToken.None);

            foreach ((int machineId, MachineTile tile) in _machineTiles)
            {
                tile.ShowKpi(_kpiReport.FindMachine(machineId));
            }

            _linePanel.ShowKpi(_kpiReport);

            // İş emri ilerlemesi de aynı turda yenilenir (makine başına bir sorgu).
            foreach ((int machineId, MachineTile tile) in _machineTiles.ToArray())
            {
                MachineProductionStatus status = await _productionPresenter.LoadAsync(machineId, CancellationToken.None);
                tile.ShowWorkOrder(status.ActiveOrder);
            }
        }
        catch (Exception)
        {
            // Bağlantı kopmuş olabilir; zamanlayıcı bir sonraki turda tekrar dener.
        }
        finally
        {
            _isLoadingKpi = false;
        }
    }

    private MachineTile CreateTile(int machineId)
    {
        var tile = new MachineTile { Margin = new Padding(TileMargin) };
        tile.Click += (_, _) => MachineSelected?.Invoke(this, machineId);
        return tile;
    }

    private void RemoveTilesOfDeletedMachines(HmiSnapshot snapshot)
    {
        int[] deletedMachineIds = _machineTiles.Keys
            .Where(machineId => snapshot.Machines.All(machine => machine.Id != machineId))
            .ToArray();

        foreach (int machineId in deletedMachineIds)
        {
            MachineTile tile = _machineTiles[machineId];
            _machineTiles.Remove(machineId);
            _tilePanel.Controls.Remove(tile);
            tile.Dispose();
        }
    }
}
