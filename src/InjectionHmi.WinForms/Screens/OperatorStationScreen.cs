using System.ComponentModel;
using InjectionHmi.Core.Common;
using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Presenters;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Screens;

/// <summary>
/// Operatör istasyonu: tek makinenin başındaki dokunmatik terminal ekranı. Aktif iş emri,
/// anlık değerler, makinenin alarmları, duruş sebebi girişi ve manuel hurda girişi.
/// Hat genel bakışı ve makine detayı vardiya amiri tarafındadır.
/// </summary>
internal sealed class OperatorStationScreen : UserControl, IHmiScreen
{
    // Çevrim süresi idealin bu oranından fazlaysa değer anormal (mor) gösterilir.
    private const double SlowCycleRatio = 1.1;
    private const int ValueTileRowHeight = 128;
    private const int WorkOrderRowHeight = 250;
    private const int SectionTitleHeight = 28;
    private const int GapSize = 8;

    private readonly OperatorStationPresenter _presenter;
    private readonly StationHeader _header = new() { Dock = DockStyle.Top };
    private readonly StationWorkOrderPanel _workOrderPanel = new() { Dock = DockStyle.Fill };
    private readonly StationValueTile _cycleTimeTile = new() { Dock = DockStyle.Fill };
    private readonly StationValueTile _oeeTile = new() { Dock = DockStyle.Fill };
    private readonly StationValueTile _goodTile = new() { Dock = DockStyle.Fill };
    private readonly StationValueTile _scrapTile = new() { Dock = DockStyle.Fill };
    private readonly AlarmListPanel _alarmListPanel;
    private readonly DowntimeReasonPanel _reasonPanel = new() { Dock = DockStyle.Fill };
    private readonly ScrapEntryPanel _scrapPanel = new() { Dock = DockStyle.Fill };
    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = OperatorStationPresenter.RefreshIntervalMilliseconds };

    private int? _machineId;
    private StationData? _data;
    private HmiSnapshot _snapshot = HmiSnapshot.Empty;
    private bool _isLoading;

    public OperatorStationScreen(OperatorStationPresenter presenter, AlarmAcknowledgementPresenter alarmPresenter)
    {
        ArgumentNullException.ThrowIfNull(presenter);
        ArgumentNullException.ThrowIfNull(alarmPresenter);
        _presenter = presenter;

        BackColor = HmiTheme.Background;
        _alarmListPanel = new AlarmListPanel(alarmPresenter) { Dock = DockStyle.Fill };

        // Dock sırası: gövde (Fill) önce, başlık şeridi en son eklenir ki en üstte olsun.
        Controls.Add(CreateBody());
        Controls.Add(_header);

        _reasonPanel.ReasonSelected += async (_, e) => await AssignReasonAsync(e.DowntimeEventId, e.ReasonId);
        _scrapPanel.ScrapRequested += async (_, e) => await RecordScrapAsync(e);
        _refreshTimer.Tick += async (_, _) => await ReloadAsync();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control View => this;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? MachineId => _machineId;

    public void ShowMachine(int machineId)
    {
        if (_machineId != machineId)
        {
            _machineId = machineId;
            _data = null;
            _workOrderPanel.ShowLoading();
            _reasonPanel.ShowTarget(null, _presenter.UtcNow);
            _reasonPanel.ShowMessage(string.Empty, isError: false);
            _scrapPanel.Reset();
            _scrapPanel.ShowMessage(string.Empty, isError: false);
        }

        _refreshTimer.Start();
        _ = ReloadAsync();
    }

    /// <summary>Ekran gizlenince veritabanı yenilemesi durur.</summary>
    public void StopRefreshing() => _refreshTimer.Stop();

    public void ShowSnapshot(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _snapshot = snapshot;

        if (_machineId is not { } machineId)
        {
            return;
        }

        MachineSnapshot? machine = snapshot.Machines.FirstOrDefault(candidate => candidate.Id == machineId);
        _header.ShowMachine(machine, _presenter.UtcNow);
        _alarmListPanel.ShowAlarms(snapshot.GetMachineAlarms(machineId), snapshot);
        ShowCycleTime(snapshot.FindTag(machineId, LineTagNames.CycleTime));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _refreshTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    private TableLayoutPanel CreateBody()
    {
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(GapSize),
            BackColor = HmiTheme.Background,
        };

        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        body.Controls.Add(CreateLeftColumn(), 0, 0);
        body.Controls.Add(CreateRightColumn(), 1, 0);
        return body;
    }

    private TableLayoutPanel CreateLeftColumn()
    {
        var column = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 0, GapSize / 2, 0) };
        column.RowStyles.Add(new RowStyle(SizeType.Absolute, WorkOrderRowHeight));
        column.RowStyles.Add(new RowStyle(SizeType.Absolute, ValueTileRowHeight));
        column.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var tiles = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0, GapSize, 0, GapSize) };

        foreach (StationValueTile tile in new[] { _cycleTimeTile, _oeeTile, _goodTile, _scrapTile })
        {
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tile.Margin = new Padding(0, 0, GapSize, 0);
            tiles.Controls.Add(tile);
        }

        var alarmSection = new Panel { Dock = DockStyle.Fill, BackColor = HmiTheme.Surface, Margin = Padding.Empty };
        var alarmTitle = new Label
        {
            Text = UiText.MachineAlarmsTitle,
            Font = HmiTheme.TitleFont,
            ForeColor = HmiTheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = SectionTitleHeight,
            TextAlign = ContentAlignment.MiddleLeft,
        };

        alarmSection.Controls.Add(_alarmListPanel);
        alarmSection.Controls.Add(alarmTitle);

        _workOrderPanel.Margin = Padding.Empty;
        column.Controls.Add(_workOrderPanel, 0, 0);
        column.Controls.Add(tiles, 0, 1);
        column.Controls.Add(alarmSection, 0, 2);

        ShowEmptyTiles();
        return column;
    }

    private TableLayoutPanel CreateRightColumn()
    {
        var column = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(GapSize / 2, 0, 0, 0) };
        column.RowStyles.Add(new RowStyle(SizeType.Percent, 56F));
        column.RowStyles.Add(new RowStyle(SizeType.Percent, 44F));

        _reasonPanel.Margin = new Padding(0, 0, 0, GapSize);
        _scrapPanel.Margin = Padding.Empty;
        column.Controls.Add(_reasonPanel, 0, 0);
        column.Controls.Add(_scrapPanel, 0, 1);
        return column;
    }

    private async Task ReloadAsync()
    {
        if (_isLoading || _machineId is not { } machineId)
        {
            return;
        }

        _isLoading = true;

        try
        {
            IReadOnlyList<DowntimeReasonSummary> reasons = await _presenter.GetReasonsAsync(CancellationToken.None);
            StationData data = await _presenter.LoadAsync(machineId, CancellationToken.None);

            // Yükleme sürerken başka makineye geçildiyse sonuç kullanılmaz.
            if (_machineId != machineId)
            {
                return;
            }

            _data = data;
            _reasonPanel.SetReasons(reasons);
            ShowData(data);
        }
        catch (Exception)
        {
            // Bağlantı kopmuş olabilir; zamanlayıcı bir sonraki turda tekrar dener.
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void ShowData(StationData data)
    {
        DateTime nowUtc = _presenter.UtcNow;
        DowntimeSummary? target = OperatorStationPresenter.SelectReasonTarget(data.Status.RecentDowntimes);

        _workOrderPanel.ShowStatus(data.Status, nowUtc);
        _reasonPanel.ShowTarget(target, nowUtc);
        _header.ShowShift(
            UiText.DescribeShift(data.Report.Period),
            _presenter.OperatorName,
            isWaitingForReason: target is { IsOpen: true, HasReason: false });

        if (data.ShiftKpi is { } kpi)
        {
            _oeeTile.ShowValue(
                UiText.StationOeeCaption,
                ValueFormatter.FormatPercent(kpi.Oee),
                UiText.TileKpiDetail(
                    ValueFormatter.FormatPercent(kpi.Availability),
                    ValueFormatter.FormatPercent(kpi.Performance),
                    ValueFormatter.FormatPercent(kpi.Quality)));
            _goodTile.ShowValue(UiText.StationGoodCaption, ValueFormatter.FormatCount(kpi.GoodCount), UiText.ThisShift);
            _scrapTile.ShowValue(UiText.StationScrapCaption, ValueFormatter.FormatCount(kpi.ScrapCount), UiText.ThisShift);
        }

        if (_machineId is { } machineId)
        {
            ShowCycleTime(_snapshot.FindTag(machineId, LineTagNames.CycleTime));
        }
    }

    private void ShowCycleTime(TagSnapshot? cycleTime)
    {
        double? idealSeconds = _data?.Status.ActiveOrder?.IdealCycleTimeSeconds;
        string detail = idealSeconds is { } ideal
            ? UiText.IdealCycleTime(ValueFormatter.FormatNumber(ideal, 1))
            : string.Empty;

        if (cycleTime?.Value is not { IsGood: true } value)
        {
            _cycleTimeTile.ShowValue(UiText.StationCycleTimeCaption, UiText.NoValue, detail);
            return;
        }

        bool isSlow = idealSeconds is { } idealTime && value.Value > idealTime * SlowCycleRatio;
        _cycleTimeTile.ShowValue(
            UiText.StationCycleTimeCaption,
            ValueFormatter.FormatWithUnit(value.Value, 1, cycleTime.Unit),
            detail,
            isAbnormal: isSlow);
    }

    private void ShowEmptyTiles()
    {
        _cycleTimeTile.ShowValue(UiText.StationCycleTimeCaption, UiText.NoValue, string.Empty);
        _oeeTile.ShowValue(UiText.StationOeeCaption, UiText.NoValue, string.Empty);
        _goodTile.ShowValue(UiText.StationGoodCaption, UiText.NoValue, UiText.ThisShift);
        _scrapTile.ShowValue(UiText.StationScrapCaption, UiText.NoValue, UiText.ThisShift);
    }

    private async Task AssignReasonAsync(long downtimeEventId, int reasonId)
    {
        _reasonPanel.SetBusy(true);

        try
        {
            Result result = await _presenter.AssignReasonAsync(downtimeEventId, reasonId, CancellationToken.None);
            _reasonPanel.ShowMessage(
                result.IsSuccess ? UiText.ReasonSaved : UiText.DescribeStationError(result.Error),
                isError: result.IsFailure);
        }
        catch (Exception)
        {
            _reasonPanel.ShowMessage(UiText.SaveFailed, isError: true);
        }
        finally
        {
            _reasonPanel.SetBusy(false);
        }

        await ReloadAsync();
    }

    private async Task RecordScrapAsync(ScrapRequestedEventArgs request)
    {
        if (_machineId is not { } machineId)
        {
            return;
        }

        _scrapPanel.SetBusy(true);

        try
        {
            Result result = await _presenter.RecordScrapAsync(machineId, request.Reason, request.Quantity, CancellationToken.None);

            if (result.IsSuccess)
            {
                _scrapPanel.Reset();
                _scrapPanel.ShowMessage(
                    UiText.ScrapSaved(ValueFormatter.FormatCount(request.Quantity), UiText.DescribeScrapReason(request.Reason)),
                    isError: false);
            }
            else
            {
                _scrapPanel.ShowMessage(UiText.DescribeStationError(result.Error), isError: true);
            }
        }
        catch (Exception)
        {
            _scrapPanel.ShowMessage(UiText.SaveFailed, isError: true);
        }
        finally
        {
            _scrapPanel.SetBusy(false);
        }

        await ReloadAsync();
    }
}
