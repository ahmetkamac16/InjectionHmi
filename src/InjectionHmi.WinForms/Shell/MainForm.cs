using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Navigation;
using InjectionHmi.WinForms.Screens;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Shell;

/// <summary>
/// Uygulamanın ana penceresi (shell): menü, alarm bandı, gezinme çubuğu, ekran alanı ve durum çubuğu.
/// Ekranlar arasındaki gezinmeyi yönetir ve her yeni anlık görüntüyü yalnızca görünen ekrana iletir.
/// </summary>
internal partial class MainForm : Form
{
    private readonly IHmiStateStore _stateStore;
    private readonly ISimulationControl _simulationControl;
    private readonly OverviewScreen _overviewScreen;
    private readonly MachineDetailScreen _machineDetailScreen;
    private readonly AlarmSummaryScreen _alarmSummaryScreen;

    private readonly MenuStrip _menuStrip = new();
    private readonly AlarmBanner _alarmBanner = new() { Dock = DockStyle.Top, Cursor = Cursors.Hand };
    private readonly NavigationBar _navigationBar = new() { Dock = DockStyle.Top };
    private readonly Panel _screenHost = new() { Dock = DockStyle.Fill };
    private readonly StatusStrip _statusStrip = new();
    private readonly ToolStripStatusLabel _connectionLabel = new();
    private readonly ToolStripStatusLabel _lastSynchronizedLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _simulationLabel = new();
    private readonly ToolStripStatusLabel _tagCountLabel = new();
    private readonly ToolStripStatusLabel _alarmCountLabel = new();

    private ScreenKind _currentScreen = ScreenKind.Overview;

    public MainForm(
        IHmiStateStore stateStore,
        ISimulationControl simulationControl,
        OverviewScreen overviewScreen,
        MachineDetailScreen machineDetailScreen,
        AlarmSummaryScreen alarmSummaryScreen)
    {
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(simulationControl);
        ArgumentNullException.ThrowIfNull(overviewScreen);
        ArgumentNullException.ThrowIfNull(machineDetailScreen);
        ArgumentNullException.ThrowIfNull(alarmSummaryScreen);

        _stateStore = stateStore;
        _simulationControl = simulationControl;
        _overviewScreen = overviewScreen;
        _machineDetailScreen = machineDetailScreen;
        _alarmSummaryScreen = alarmSummaryScreen;

        InitializeComponent();
        Text = UiText.MainWindowTitle;
        BackColor = HmiTheme.Background;

        // Dock sırası: önce eklenen en içte yerleşir. Ekran alanı → gezinme → alarm bandı → menü
        // sırasıyla eklenince yukarıdan aşağı menü, alarm bandı, gezinme ve ekran alanı olur.
        _screenHost.BackColor = HmiTheme.Background;
        Controls.Add(_screenHost);
        Controls.Add(_navigationBar);
        Controls.Add(_alarmBanner);
        CreateMenu();
        CreateStatusBar();

        _overviewScreen.MachineSelected += (_, machineId) => ShowMachineDetail(machineId);
        _navigationBar.OverviewRequested += (_, _) => ShowScreen(ScreenKind.Overview);
        _navigationBar.AlarmSummaryRequested += (_, _) => ShowScreen(ScreenKind.AlarmSummary);
        _alarmBanner.Click += (_, _) => ShowScreen(ScreenKind.AlarmSummary);

        ShowScreen(ScreenKind.Overview);
        _stateStore.SnapshotChanged += OnSnapshotChanged;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _stateStore.SnapshotChanged -= OnSnapshotChanged;
        _machineDetailScreen.StopRefreshing();
        base.OnFormClosed(e);
    }

    private void ShowMachineDetail(int machineId)
    {
        _machineDetailScreen.ShowMachine(machineId);
        ShowScreen(ScreenKind.MachineDetail);
    }

    private void ShowScreen(ScreenKind screen)
    {
        if (screen != ScreenKind.MachineDetail)
        {
            _machineDetailScreen.StopRefreshing();
        }

        _currentScreen = screen;
        IHmiScreen target = GetScreen(screen);

        _screenHost.SuspendLayout();
        _screenHost.Controls.Clear();
        target.View.Dock = DockStyle.Fill;
        _screenHost.Controls.Add(target.View);
        _screenHost.ResumeLayout();

        ShowSnapshot(_stateStore.Current);
    }

    private IHmiScreen GetScreen(ScreenKind screen) => screen switch
    {
        ScreenKind.MachineDetail => _machineDetailScreen,
        ScreenKind.AlarmSummary => _alarmSummaryScreen,
        _ => _overviewScreen,
    };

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
        // Detayı açık olan makine silindiyse genel bakışa dönülür.
        if (_currentScreen == ScreenKind.MachineDetail
            && snapshot.Machines.Count > 0
            && snapshot.Machines.All(machine => machine.Id != _machineDetailScreen.MachineId))
        {
            ShowScreen(ScreenKind.Overview);
            return;
        }

        _alarmBanner.ShowAlarms(snapshot);
        _navigationBar.ShowLocation(_currentScreen, snapshot.FindMachineCode(_machineDetailScreen.MachineId));
        _navigationBar.ShowActiveAlarmCount(snapshot.ActiveAlarmCount);
        GetScreen(_currentScreen).ShowSnapshot(snapshot);
        ShowStatusBar(snapshot);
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
