using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Presenters;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Alarm listesi ve onay düğmeleri. Alarm özeti ekranında ve makine detay ekranında kullanılır.
/// Liste operatörün ilgilenmesi gereken sırayla gösterilir.
/// </summary>
internal sealed class AlarmListPanel : UserControl
{
    private const int ToolbarHeight = 40;
    private const int ButtonWidth = 170;
    private const int ToolbarPadding = 6;

    private readonly AlarmAcknowledgementPresenter _presenter;
    private readonly ListView _listView = new DoubleBufferedListView();
    private readonly Button _acknowledgeSelectedButton = new();
    private readonly Button _acknowledgeAllButton = new();
    private readonly Label _resultLabel = new();
    private IReadOnlyList<AlarmSnapshot> _alarms = [];
    private bool _isAcknowledging;

    public AlarmListPanel(AlarmAcknowledgementPresenter presenter)
    {
        ArgumentNullException.ThrowIfNull(presenter);
        _presenter = presenter;

        BackColor = HmiTheme.Surface;
        CreateList();
        CreateToolbar();
    }

    public void ShowAlarms(IReadOnlyList<AlarmSnapshot> alarms, HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(alarms);
        ArgumentNullException.ThrowIfNull(snapshot);

        IReadOnlyList<AlarmSnapshot> orderedAlarms = alarms.OrderByUrgency();

        // Liste yalnızca alarmlar değiştiyse yeniden doldurulur; seçim ve kaydırma korunur.
        if (orderedAlarms.SequenceEqual(_alarms))
        {
            return;
        }

        HashSet<long> selectedIds = GetSelectedAlarmIds().ToHashSet();
        _alarms = orderedAlarms;

        _listView.BeginUpdate();
        _listView.Items.Clear();

        foreach (AlarmSnapshot alarm in orderedAlarms)
        {
            ListViewItem item = CreateItem(alarm, snapshot);
            item.Selected = selectedIds.Contains(alarm.EventId);
            _listView.Items.Add(item);
        }

        _listView.EndUpdate();
        UpdateButtons();
    }

    private void CreateList()
    {
        _listView.Dock = DockStyle.Fill;
        _listView.View = View.Details;
        _listView.FullRowSelect = true;
        _listView.HideSelection = false;
        _listView.BackColor = HmiTheme.Surface;
        _listView.ForeColor = HmiTheme.TextPrimary;
        _listView.Font = HmiTheme.CaptionFont;
        _listView.SmallImageList = AlarmIndicatorImages.Create();

        _listView.Columns.Add(UiText.AlarmColumnPriority, 70);
        _listView.Columns.Add(UiText.AlarmColumnTime, 75);
        _listView.Columns.Add(UiText.AlarmColumnSource, 60);
        _listView.Columns.Add(UiText.AlarmColumnMessage, 200);
        _listView.Columns.Add(UiText.AlarmColumnValue, 90);
        _listView.Columns.Add(UiText.AlarmColumnState, 110);
        _listView.Columns.Add(UiText.AlarmColumnOperatorAction, 380);

        _listView.SelectedIndexChanged += (_, _) => UpdateButtons();

        Controls.Add(_listView);
    }

    private void CreateToolbar()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = ToolbarHeight,
            Padding = new Padding(ToolbarPadding),
            BackColor = HmiTheme.Surface,
        };

        _acknowledgeSelectedButton.Text = UiText.AcknowledgeSelected;
        _acknowledgeSelectedButton.Width = ButtonWidth;
        _acknowledgeSelectedButton.Click += async (_, _) => await AcknowledgeAsync(GetSelectedAlarmIds());

        _acknowledgeAllButton.Text = UiText.AcknowledgeAll;
        _acknowledgeAllButton.Width = ButtonWidth;
        _acknowledgeAllButton.Click += async (_, _) => await AcknowledgeAsync(
            _alarms.Where(alarm => alarm.IsUnacknowledged).Select(alarm => alarm.EventId).ToArray());

        _resultLabel.AutoSize = true;
        _resultLabel.ForeColor = HmiTheme.TextSecondary;
        _resultLabel.Padding = new Padding(ToolbarPadding, ToolbarPadding, 0, 0);

        toolbar.Controls.Add(_acknowledgeSelectedButton);
        toolbar.Controls.Add(_acknowledgeAllButton);
        toolbar.Controls.Add(_resultLabel);

        // Liste Fill olduğu için araç çubuğu ondan sonra eklenir (dock sırası).
        Controls.Add(toolbar);
        UpdateButtons();
    }

    private async Task AcknowledgeAsync(IReadOnlyCollection<long> alarmEventIds)
    {
        if (_isAcknowledging || alarmEventIds.Count == 0)
        {
            return;
        }

        _isAcknowledging = true;
        UpdateButtons();

        try
        {
            int acknowledgedCount = await _presenter.AcknowledgeAsync(alarmEventIds, CancellationToken.None);
            _resultLabel.Text = UiText.AcknowledgedAlarmCount(acknowledgedCount);
        }
        catch (Exception)
        {
            // Bağlantı kopmuş olabilir; operatör tekrar deneyebilir.
            _resultLabel.Text = UiText.AcknowledgeFailed;
        }
        finally
        {
            _isAcknowledging = false;
            UpdateButtons();
        }
    }

    private long[] GetSelectedAlarmIds() =>
        _listView.SelectedItems.Cast<ListViewItem>().Select(item => (long)item.Tag!).ToArray();

    private void UpdateButtons()
    {
        bool hasUnacknowledgedSelection = _listView.SelectedItems
            .Cast<ListViewItem>()
            .Any(item => _alarms.Any(alarm => alarm.EventId == (long)item.Tag! && alarm.IsUnacknowledged));

        _acknowledgeSelectedButton.Enabled = !_isAcknowledging && hasUnacknowledgedSelection;
        _acknowledgeAllButton.Enabled = !_isAcknowledging && _alarms.Any(alarm => alarm.IsUnacknowledged);
    }

    private static ListViewItem CreateItem(AlarmSnapshot alarm, HmiSnapshot snapshot)
    {
        TagSnapshot? tag = snapshot.Tags.FirstOrDefault(candidate => candidate.Id == alarm.TagId);
        string value = tag is null
            ? ValueFormatter.FormatNumber(alarm.ValueAtRaise, 1)
            : ValueFormatter.FormatWithUnit(alarm.ValueAtRaise, ValueFormatter.GetDecimals(tag), tag.Unit);

        var item = new ListViewItem(UiText.DescribePriority(alarm.Priority))
        {
            Tag = alarm.EventId,
            ImageKey = AlarmIndicatorImages.GetKey(alarm.Priority, alarm.IsUnacknowledged),
            Font = alarm.IsUnacknowledged ? HmiTheme.CaptionBoldFont : HmiTheme.CaptionFont,
            ForeColor = alarm.IsActive ? HmiTheme.TextPrimary : HmiTheme.TextSecondary,
        };

        item.SubItems.Add(ValueFormatter.FormatLocalTime(alarm.RaisedAt));
        item.SubItems.Add(snapshot.FindMachineCode(alarm.MachineId) ?? UiText.LineSource);
        item.SubItems.Add(alarm.Message);
        item.SubItems.Add(value);
        item.SubItems.Add(UiText.DescribeAlarmState(alarm.State));
        item.SubItems.Add(alarm.OperatorAction);

        return item;
    }

    private sealed class DoubleBufferedListView : ListView
    {
        public DoubleBufferedListView()
        {
            DoubleBuffered = true;
        }
    }
}
