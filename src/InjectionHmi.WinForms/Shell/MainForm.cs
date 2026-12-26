using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Users;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Hosting;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Navigation;
using InjectionHmi.WinForms.Presenters;
using InjectionHmi.WinForms.Screens;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Shell;

/// <summary>
/// Uygulamanın ana penceresi (shell): menü, alarm bandı, gezinme çubuğu, ekran alanı ve durum çubuğu.
/// Ekranlar arasındaki gezinmeyi yönetir, her yeni anlık görüntüyü yalnızca görünen ekrana iletir ve
/// her ekran ile menü için giriş yapmış kullanıcının yetkisini kontrol eder.
/// </summary>
internal partial class MainForm : Form
{
    private const int StatusDotSize = 12;

    private readonly IHmiStateStore _stateStore;
    private readonly ISimulationControl _simulationControl;
    private readonly UserSessionContext _sessionContext;
    private readonly LoginPresenter _loginPresenter;
    private readonly OverviewScreen _overviewScreen;
    private readonly MachineDetailScreen _machineDetailScreen;
    private readonly AlarmSummaryScreen _alarmSummaryScreen;
    private readonly OperatorStationScreen _operatorStationScreen;
    private readonly LoginScreen _loginScreen;
    private readonly InitialSetupScreen _initialSetupScreen;
    private readonly UserAdministrationScreen _userAdministrationScreen;

    private readonly MenuStrip _menuStrip = new();
    private readonly AlarmBanner _alarmBanner = new() { Dock = DockStyle.Top };
    private readonly NavigationBar _navigationBar = new() { Dock = DockStyle.Top };
    private readonly Panel _screenHost = new() { Dock = DockStyle.Fill };
    private readonly StatusStrip _statusStrip = new();
    private readonly ToolStripStatusLabel _connectionLabel = new();
    private readonly ToolStripStatusLabel _lastSynchronizedLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _simulationLabel = new();
    private readonly ToolStripStatusLabel _tagCountLabel = new();
    private readonly ToolStripStatusLabel _alarmCountLabel = new();

    // Bağlantı noktası: bağlıyken gri, bağlanırken soluk, kopukken mor (anormal).
    private readonly Bitmap _connectedDot = HmiDrawing.CreateStatusDot(HmiTheme.TextSecondary, StatusDotSize);
    private readonly Bitmap _connectingDot = HmiDrawing.CreateStatusDot(HmiTheme.TextMuted, StatusDotSize);
    private readonly Bitmap _disconnectedDot = HmiDrawing.CreateStatusDot(HmiTheme.Abnormal, StatusDotSize);

    private ToolStripMenuItem? _stationMenu;
    private ToolStripMenuItem? _simulationMenu;
    private ToolStripMenuItem? _administrationMenu;
    private ToolStripMenuItem? _sessionMenu;
    private ScreenKind _currentScreen = ScreenKind.Login;

    public MainForm(
        IHmiStateStore stateStore,
        ISimulationControl simulationControl,
        UserSessionContext sessionContext,
        LoginPresenter loginPresenter,
        OverviewScreen overviewScreen,
        MachineDetailScreen machineDetailScreen,
        AlarmSummaryScreen alarmSummaryScreen,
        OperatorStationScreen operatorStationScreen,
        LoginScreen loginScreen,
        InitialSetupScreen initialSetupScreen,
        UserAdministrationScreen userAdministrationScreen)
    {
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(simulationControl);
        ArgumentNullException.ThrowIfNull(sessionContext);
        ArgumentNullException.ThrowIfNull(loginPresenter);
        ArgumentNullException.ThrowIfNull(overviewScreen);
        ArgumentNullException.ThrowIfNull(machineDetailScreen);
        ArgumentNullException.ThrowIfNull(alarmSummaryScreen);
        ArgumentNullException.ThrowIfNull(operatorStationScreen);
        ArgumentNullException.ThrowIfNull(loginScreen);
        ArgumentNullException.ThrowIfNull(initialSetupScreen);
        ArgumentNullException.ThrowIfNull(userAdministrationScreen);

        _stateStore = stateStore;
        _simulationControl = simulationControl;
        _sessionContext = sessionContext;
        _loginPresenter = loginPresenter;
        _overviewScreen = overviewScreen;
        _machineDetailScreen = machineDetailScreen;
        _alarmSummaryScreen = alarmSummaryScreen;
        _operatorStationScreen = operatorStationScreen;
        _loginScreen = loginScreen;
        _initialSetupScreen = initialSetupScreen;
        _userAdministrationScreen = userAdministrationScreen;

        InitializeComponent();
        Text = UiText.MainWindowTitle;
        BackColor = HmiTheme.Background;

        // Menü ve durum çubuğu Windows'un mavi vurguları yerine tema grileriyle çizilir.
        ToolStripManager.Renderer = new ToolStripProfessionalRenderer(new HmiToolStripColors()) { RoundedEdges = false };
        _menuStrip.BackColor = HmiTheme.Surface;
        _menuStrip.Font = HmiTheme.BannerFont;
        _menuStrip.Padding = new Padding(HmiTheme.SpacingSmall, 2, 0, 2);
        _statusStrip.BackColor = HmiTheme.Surface;
        _statusStrip.Font = HmiTheme.CaptionFont;
        _statusStrip.SizingGrip = false;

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
        _loginScreen.SignedIn += (_, _) => ShowStartScreenOfUser();
        _initialSetupScreen.SetupCompleted += async (_, _) => await ShowLoginAsync();
        _sessionContext.SessionChanged += (_, _) => UpdateMenus();

        UpdateMenus();
        ShowScreen(ScreenKind.Login);
        _stateStore.SnapshotChanged += OnSnapshotChanged;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);

        // Hiç kullanıcı yoksa ilk yönetici hesabı oluşturulur; varsayılan parola yoktur.
        try
        {
            if (await _loginPresenter.IsSetupRequiredAsync(CancellationToken.None))
            {
                ShowScreen(ScreenKind.InitialSetup);
                return;
            }
        }
        catch (Exception)
        {
            // Veritabanına ulaşılamadıysa giriş ekranı kendi hata mesajını gösterir.
        }

        await ShowLoginAsync();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _stateStore.SnapshotChanged -= OnSnapshotChanged;
        _machineDetailScreen.StopRefreshing();
        _operatorStationScreen.StopRefreshing();
        _connectedDot.Dispose();
        _connectingDot.Dispose();
        _disconnectedDot.Dispose();
        base.OnFormClosed(e);
    }

    private async Task ShowLoginAsync()
    {
        ShowScreen(ScreenKind.Login);
        await _loginScreen.PrepareAsync();
    }

    /// <summary>Girişten sonra: operatör kendi istasyonuna, diğerleri genel bakışa gider.</summary>
    private void ShowStartScreenOfUser()
    {
        if (_sessionContext.Current is not { } session)
        {
            return;
        }

        if (!session.Has(Permission.ViewLine) && session.AssignedMachineId is { } machineId)
        {
            ShowOperatorStation(machineId);
            return;
        }

        ShowScreen(ScreenKind.Overview);
    }

    private async Task SignOutAsync()
    {
        _sessionContext.SignOut();
        await ShowLoginAsync();
    }

    private void ShowMachineDetail(int machineId)
    {
        if (!_sessionContext.Has(Permission.ViewLine))
        {
            return;
        }

        _machineDetailScreen.ShowMachine(machineId);
        ShowScreen(ScreenKind.MachineDetail);
    }

    private void ShowOperatorStation(int machineId)
    {
        if (_sessionContext.Current?.CanOpenStation(machineId) != true)
        {
            return;
        }

        _operatorStationScreen.ShowMachine(machineId);
        ShowScreen(ScreenKind.OperatorStation);
    }

    private async Task ShowUserAdministrationAsync()
    {
        if (!_sessionContext.Has(Permission.ManageUsers))
        {
            return;
        }

        ShowScreen(ScreenKind.UserAdministration);
        await _userAdministrationScreen.PrepareAsync();
    }

    /// <summary>Ekranı gösterebilmek için gereken yetki; giriş ve kurulum herkese açıktır.</summary>
    private bool CanShow(ScreenKind screen) => screen switch
    {
        ScreenKind.Login or ScreenKind.InitialSetup => true,
        ScreenKind.OperatorStation => _sessionContext.IsSignedIn,
        ScreenKind.UserAdministration => _sessionContext.Has(Permission.ManageUsers),
        _ => _sessionContext.Has(Permission.ViewLine),
    };

    private void ShowScreen(ScreenKind screen)
    {
        if (!CanShow(screen))
        {
            return;
        }

        if (screen != ScreenKind.MachineDetail)
        {
            _machineDetailScreen.StopRefreshing();
        }

        if (screen != ScreenKind.OperatorStation)
        {
            _operatorStationScreen.StopRefreshing();
        }

        _currentScreen = screen;
        IHmiScreen target = GetScreen(screen);

        bool isSignInScreen = screen is ScreenKind.Login or ScreenKind.InitialSetup;
        _navigationBar.Visible = !isSignInScreen;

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
        ScreenKind.OperatorStation => _operatorStationScreen,
        ScreenKind.Login => _loginScreen,
        ScreenKind.InitialSetup => _initialSetupScreen,
        ScreenKind.UserAdministration => _userAdministrationScreen,
        _ => _overviewScreen,
    };

    private void CreateMenu()
    {
        _sessionMenu = new ToolStripMenuItem { Alignment = ToolStripItemAlignment.Right };
        var signOutItem = new ToolStripMenuItem(UiText.SessionMenuSignOut);
        signOutItem.Click += async (_, _) => await SignOutAsync();
        _sessionMenu.DropDownItems.Add(signOutItem);

        _stationMenu = new OperatorStationMenuBuilder(_stateStore, ShowOperatorStation).CreateMenu();
        _simulationMenu = new SimulationMenuBuilder(_simulationControl, _stateStore).CreateMenu();

        _administrationMenu = new ToolStripMenuItem(UiText.AdministrationMenu);
        var usersItem = new ToolStripMenuItem(UiText.UsersMenu);
        usersItem.Click += async (_, _) => await ShowUserAdministrationAsync();
        _administrationMenu.DropDownItems.Add(usersItem);

        _menuStrip.Items.AddRange(new ToolStripItem[] { _stationMenu, _simulationMenu, _administrationMenu, _sessionMenu });

        MainMenuStrip = _menuStrip;
        Controls.Add(_menuStrip);
    }

    /// <summary>Menüler yetkiye göre gösterilir; giriş yokken hiçbiri görünmez.</summary>
    private void UpdateMenus()
    {
        UserSession? session = _sessionContext.Current;

        _stationMenu!.Visible = _sessionContext.Has(Permission.ViewAllStations);
        _simulationMenu!.Visible = _sessionContext.Has(Permission.ControlSimulation);
        _administrationMenu!.Visible = _sessionContext.Has(Permission.ManageUsers);
        _sessionMenu!.Visible = session is not null;
        _sessionMenu.Text = session is null ? string.Empty : UiText.SessionMenu(session.DisplayName, session.Role);
        _alarmBanner.Cursor = _sessionContext.Has(Permission.ViewLine) ? Cursors.Hand : Cursors.Default;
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
        int? currentMachineId = GetCurrentMachineId();

        // Açık olan makine silindiyse kullanıcının başlangıç ekranına dönülür.
        if (currentMachineId is not null
            && snapshot.Machines.Count > 0
            && snapshot.Machines.All(machine => machine.Id != currentMachineId))
        {
            ShowScreen(_sessionContext.Has(Permission.ViewLine) ? ScreenKind.Overview : ScreenKind.Login);
            return;
        }

        _alarmBanner.ShowAlarms(snapshot);
        _navigationBar.ShowLocation(
            _currentScreen,
            snapshot.FindMachineCode(currentMachineId),
            _sessionContext.Has(Permission.ViewLine));
        _navigationBar.ShowActiveAlarmCount(snapshot.ActiveAlarmCount);
        GetScreen(_currentScreen).ShowSnapshot(snapshot);
        ShowStatusBar(snapshot);
    }

    private int? GetCurrentMachineId() => _currentScreen switch
    {
        ScreenKind.MachineDetail => _machineDetailScreen.MachineId,
        ScreenKind.OperatorStation => _operatorStationScreen.MachineId,
        _ => null,
    };

    private void ShowStatusBar(HmiSnapshot snapshot)
    {
        _connectionLabel.Text = UiText.DescribeConnection(snapshot.Connection);
        _connectionLabel.Image = snapshot.Connection switch
        {
            ConnectionStatus.Connected => _connectedDot,
            ConnectionStatus.Disconnected => _disconnectedDot,
            _ => _connectingDot,
        };

        _lastSynchronizedLabel.Text = snapshot.LastSynchronizedAt is null
            ? UiText.NotSynchronizedYet
            : UiText.LastSynchronized(ValueFormatter.FormatLocalTime(snapshot.LastSynchronizedAt.Value));

        _simulationLabel.Text = UiText.DescribeSimulation(_simulationControl.IsEnabled, _simulationControl.TimeScale);
        _tagCountLabel.Text = UiText.TagCount(snapshot.Tags.Count);
        _alarmCountLabel.Text = UiText.ActiveAlarmCount(snapshot.ActiveAlarmCount);
    }
}
