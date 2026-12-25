using System.Globalization;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Localization;

namespace InjectionHmi.WinForms.Shell;

/// <summary>
/// Uygulamanın ana penceresi (shell). Şimdilik yalnızca eşzamanlama durumunu gösteren
/// geçici bir durum çubuğu içerir; ekranlar sonraki adımlarda eklenecek.
/// </summary>
internal partial class MainForm : Form
{
    private const string TimeFormat = "HH:mm:ss";

    private readonly IHmiStateStore _stateStore;
    private readonly StatusStrip _statusStrip = new();
    private readonly ToolStripStatusLabel _connectionLabel = new();
    private readonly ToolStripStatusLabel _lastSynchronizedLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _tagCountLabel = new();
    private readonly ToolStripStatusLabel _alarmCountLabel = new();

    public MainForm(IHmiStateStore stateStore)
    {
        ArgumentNullException.ThrowIfNull(stateStore);
        _stateStore = stateStore;

        InitializeComponent();
        Text = UiText.MainWindowTitle;
        CreateStatusBar();

        ShowSnapshot(_stateStore.Current);
        _stateStore.SnapshotChanged += OnSnapshotChanged;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _stateStore.SnapshotChanged -= OnSnapshotChanged;
        base.OnFormClosed(e);
    }

    private void CreateStatusBar()
    {
        _statusStrip.Items.AddRange(new ToolStripItem[]
        {
            _connectionLabel,
            _lastSynchronizedLabel,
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
        _connectionLabel.Text = UiText.DescribeConnection(snapshot.Connection);

        _lastSynchronizedLabel.Text = snapshot.LastSynchronizedAt is null
            ? UiText.NotSynchronizedYet
            : UiText.LastSynchronized(
                snapshot.LastSynchronizedAt.Value.ToLocalTime().ToString(TimeFormat, CultureInfo.InvariantCulture));

        _tagCountLabel.Text = UiText.TagCount(snapshot.Tags.Count);
        _alarmCountLabel.Text = UiText.ActiveAlarmCount(snapshot.ActiveAlarmCount);
    }
}
