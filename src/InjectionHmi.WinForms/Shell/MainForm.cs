using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Shell;

/// <summary>
/// Uygulamanın ana penceresi (shell): üstte alarm bandı, ortada makine kutuları ve hat paneli,
/// altta durum çubuğu. Ekran hiyerarşisi ve gezinme bir sonraki adımda eklenecek.
/// </summary>
internal partial class MainForm : Form
{
    private const int ContentPadding = 12;
    private const int TileMargin = 8;

    private readonly IHmiStateStore _stateStore;
    private readonly ISimulationControl _simulationControl;
    private readonly MenuStrip _menuStrip = new();
    private readonly AlarmBanner _alarmBanner = new() { Dock = DockStyle.Top };
    private readonly FlowLayoutPanel _overviewPanel = new();
    private readonly LinePanel _linePanel = new();
    private readonly Dictionary<int, MachineTile> _machineTiles = [];
    private readonly StatusStrip _statusStrip = new();
    private readonly ToolStripStatusLabel _connectionLabel = new();
    private readonly ToolStripStatusLabel _lastSynchronizedLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _simulationLabel = new();
    private readonly ToolStripStatusLabel _tagCountLabel = new();
    private readonly ToolStripStatusLabel _alarmCountLabel = new();

    public MainForm(IHmiStateStore stateStore, ISimulationControl simulationControl)
    {
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(simulationControl);
        _stateStore = stateStore;
        _simulationControl = simulationControl;

        InitializeComponent();
        Text = UiText.MainWindowTitle;
        BackColor = HmiTheme.Background;

        // Dock sırası: önce eklenen en içte yerleşir. İçerik → alarm bandı → menü sırasıyla
        // eklenince menü en üstte, alarm bandı onun altında, içerik kalan alanda olur.
        CreateOverview();
        Controls.Add(_alarmBanner);
        CreateMenu();
        CreateStatusBar();

        ShowSnapshot(_stateStore.Current);
        _stateStore.SnapshotChanged += OnSnapshotChanged;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _stateStore.SnapshotChanged -= OnSnapshotChanged;
        base.OnFormClosed(e);
    }

    private void CreateOverview()
    {
        _overviewPanel.Dock = DockStyle.Fill;
        _overviewPanel.AutoScroll = true;
        _overviewPanel.Padding = new Padding(ContentPadding);
        _overviewPanel.BackColor = HmiTheme.Background;

        _linePanel.Margin = new Padding(TileMargin);
        _overviewPanel.Controls.Add(_linePanel);

        Controls.Add(_overviewPanel);
    }

    private void CreateMenu()
    {
        var simulationMenuBuilder = new SimulationMenuBuilder(_simulationControl, _stateStore);
        _menuStrip.Items.Add(simulationMenuBuilder.CreateMenu());

        MainMenuStrip = _menuStrip;
        Controls.Add(_menuStrip);
    }

    private void CreateStatusBar()
    {
        _statusStrip.Items.AddRange(new ToolStripItem[]
        {
            _connectionLabel,
            _lastSynchronizedLabel,
            _simulationLabel,
            _tagCountLabel,
            _alarmCountLabel,
        });

        Controls.Add(_statusStrip);
    }

    private void OnSnapshotChanged(object? sender, HmiSnapshot snapshot)
    {
        // Olay arka plan thread'inden gelir; kontroller yalnızca UI thread'inde güncellenir.
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke(new Action(() => ShowSnapshot(snapshot)));
        }
        catch (InvalidOperationException)
        {
            // Form kapanırken handle yok edilmiş olabilir; gösterilecek bir şey kalmadı.
        }
    }

    private void ShowSnapshot(HmiSnapshot snapshot)
    {
        _alarmBanner.ShowAlarms(snapshot);
        ShowMachineTiles(snapshot);
        _linePanel.ShowLine(snapshot);
        ShowStatusBar(snapshot);
    }

    private void ShowMachineTiles(HmiSnapshot snapshot)
    {
        _overviewPanel.SuspendLayout();

        foreach (MachineSnapshot machine in snapshot.Machines)
        {
            if (!_machineTiles.TryGetValue(machine.Id, out MachineTile? tile))
            {
                tile = new MachineTile { Margin = new Padding(TileMargin) };
                _machineTiles.Add(machine.Id, tile);

                // Makine kutuları hat panelinden önce gelsin.
                _overviewPanel.Controls.Add(tile);
                _overviewPanel.Controls.SetChildIndex(tile, _machineTiles.Count - 1);
            }

            tile.ShowMachine(machine, snapshot);
        }

        RemoveTilesOfDeletedMachines(snapshot);
        _overviewPanel.ResumeLayout();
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
            _overviewPanel.Controls.Remove(tile);
            tile.Dispose();
        }
    }

    private void ShowStatusBar(HmiSnapshot snapshot)
    {
        _connectionLabel.Text = UiText.DescribeConnection(snapshot.Connection);

        _lastSynchronizedLabel.Text = snapshot.LastSynchronizedAt is null
            ? UiText.NotSynchronizedYet
            : UiText.LastSynchronized(ValueFormatter.FormatLocalTime(snapshot.LastSynchronizedAt.Value));

        _simulationLabel.Text = UiText.DescribeSimulation(_simulationControl.IsEnabled, _simulationControl.TimeScale);
        _tagCountLabel.Text = UiText.TagCount(snapshot.Tags.Count);
        _alarmCountLabel.Text = UiText.ActiveAlarmCount(snapshot.ActiveAlarmCount);
    }
}
