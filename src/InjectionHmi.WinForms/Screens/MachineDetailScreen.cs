using System.ComponentModel;
using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.Core.WorkOrders;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Presenters;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Screens;

/// <summary>
/// Seviye 3 – Makine detayı: proses değerleri bağlamlı göstergelerle ve son 30 dakikanın
/// trendiyle; yanında aktif iş emri, makinenin alarmları, son duruşlar ve vardiya OEE'si
/// (bu vardiya / önceki vardiya).
/// </summary>
internal sealed class MachineDetailScreen : UserControl, IHmiScreen
{
    private const int GaugeColumnWidth = 320;
    private const int RowHeight = 116;
    private const int ContentPadding = HmiTheme.Spacing;
    private const int TrendRefreshIntervalMilliseconds = 10_000;
    private const int ShiftButtonWidth = 150;
    private const int ShiftButtonRowHeight = HmiButton.CompactHeight + HmiTheme.SpacingSmall;

    // Detay ekranında gösterilen proses değerleri (sırasıyla).
    private static readonly string[] _processTagNames =
    [
        LineTagNames.CycleTime,
        LineTagNames.Cushion,
        LineTagNames.InjectionPressurePeak,
        LineTagNames.MeltTemperature,
        LineTagNames.MoldTemperature,
        LineTagNames.HydraulicOilTemp,
        LineTagNames.ClampForce,
    ];

    private readonly MachineDetailPresenter _presenter;
    private readonly MachineHeaderCard _headerCard = new() { Dock = DockStyle.Fill };
    private readonly KpiPanel _kpiPanel = new() { Dock = DockStyle.Fill, ShowCard = false };
    private readonly HmiButton _previousShiftButton = HmiButton.CreateCompact(UiText.PreviousShiftButton, ShiftButtonWidth);
    private readonly HmiButton _currentShiftButton = HmiButton.CreateCompact(UiText.CurrentShiftButton, ShiftButtonWidth);
    private readonly ShiftKpiPresenter _kpiPresenter;
    private readonly ProductionStatusPresenter _productionPresenter;
    private readonly WorkOrderPanel _workOrderPanel = new() { Dock = DockStyle.Fill };
    private readonly DowntimeListPanel _downtimeListPanel = new() { Dock = DockStyle.Fill };
    private readonly ContextGauge[] _gauges;
    private readonly TrendChart[] _trendCharts;
    private readonly AlarmListPanel _alarmListPanel;
    private readonly System.Windows.Forms.Timer _trendTimer = new() { Interval = TrendRefreshIntervalMilliseconds };

    private int? _machineId;
    private int? _trendsLoadedForMachineId;
    private bool _isLoadingTrends;
    private HmiSnapshot _snapshot = HmiSnapshot.Empty;
    private int _kpiShiftOffset;
    private bool _isLoadingKpi;
    private bool _isLoadingProduction;

    public MachineDetailScreen(
        MachineDetailPresenter presenter,
        AlarmAcknowledgementPresenter alarmPresenter,
        ShiftKpiPresenter kpiPresenter,
        ProductionStatusPresenter productionPresenter)
    {
        ArgumentNullException.ThrowIfNull(presenter);
        ArgumentNullException.ThrowIfNull(alarmPresenter);
        ArgumentNullException.ThrowIfNull(kpiPresenter);
        ArgumentNullException.ThrowIfNull(productionPresenter);
        _presenter = presenter;
        _kpiPresenter = kpiPresenter;
        _productionPresenter = productionPresenter;

        BackColor = HmiTheme.Background;
        _gauges = _processTagNames.Select(_ => new ContextGauge { Dock = DockStyle.Fill, ShowCard = false }).ToArray();
        _trendCharts = _processTagNames.Select(_ => new TrendChart { Dock = DockStyle.Fill }).ToArray();
        _alarmListPanel = new AlarmListPanel(alarmPresenter) { Dock = DockStyle.Fill };

        // Dock sırası: önce eklenen en içte yerleşir; başlık en son eklenir ki en üstte olsun.
        Controls.Add(CreateBody());
        Controls.Add(CreateHeader());

        _trendTimer.Tick += async (_, _) =>
        {
            await ReloadTrendsAsync();
            await ReloadKpiAsync();
            await ReloadProductionAsync();
        };
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control View => this;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? MachineId => _machineId;

    /// <summary>Gösterilecek makineyi seçer; trendler hemen yüklenir.</summary>
    public void ShowMachine(int machineId)
    {
        if (_machineId != machineId)
        {
            _machineId = machineId;
            _trendsLoadedForMachineId = null;

            foreach (TrendChart chart in _trendCharts)
            {
                chart.SetHistory([]);
            }

            _kpiShiftOffset = 0;
            UpdateShiftButtons();
            _kpiPanel.ShowKpi(UiText.KpiLoading, oee: null);
            _workOrderPanel.ShowLoading();
            _downtimeListPanel.ShowDowntimes([], _productionPresenter.UtcNow);
        }

        _trendTimer.Start();
        _ = ReloadKpiAsync();
        _ = ReloadProductionAsync();
    }

    /// <summary>Ekran gizlenince trend yenilemesi durur.</summary>
    public void StopRefreshing() => _trendTimer.Stop();

    public void ShowSnapshot(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _snapshot = snapshot;

        if (_machineId is not { } machineId)
        {
            return;
        }

        MachineSnapshot? machine = snapshot.Machines.FirstOrDefault(candidate => candidate.Id == machineId);
        ShowHeader(machine);

        for (int index = 0; index < _processTagNames.Length; index++)
        {
            TagSnapshot? tag = snapshot.FindTag(machineId, _processTagNames[index]);
            _gauges[index].ShowTag(tag);
            _trendCharts[index].Render(tag, _presenter.UtcNow, MachineDetailPresenter.TrendWindow);
        }

        _alarmListPanel.ShowAlarms(snapshot.GetMachineAlarms(machineId), snapshot);

        if (_trendsLoadedForMachineId != machineId)
        {
            _ = ReloadTrendsAsync();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _trendTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    private Control CreateHeader()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = MachineHeaderCard.CardHeight + ContentPadding,
            Padding = new Padding(ContentPadding, ContentPadding, ContentPadding, 0),
            BackColor = HmiTheme.Background,
        };

        header.Controls.Add(_headerCard);
        return header;
    }

    private Control CreateBody()
    {
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(ContentPadding / 2),
            BackColor = HmiTheme.Background,
        };

        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        body.Controls.Add(CreateProcessSection(), 0, 0);
        body.Controls.Add(CreateSideSection(), 1, 0);

        return body;
    }

    /// <summary>Her proses değeri için bir kart: solda bağlamlı gösterge, sağda trend.</summary>
    private Control CreateProcessSection()
    {
        var scrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = HmiTheme.Background };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 1,
            RowCount = _processTagNames.Length,
            Height = _processTagNames.Length * RowHeight,
            BackColor = HmiTheme.Background,
        };

        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int index = 0; index < _processTagNames.Length; index++)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));

            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, GaugeColumnWidth));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            row.Controls.Add(_gauges[index], 0, 0);
            row.Controls.Add(_trendCharts[index], 1, 0);

            var card = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(ContentPadding / 2) };
            card.Controls.Add(row);
            grid.Controls.Add(card, 0, index);
        }

        scrollPanel.Controls.Add(grid);
        return scrollPanel;
    }

    /// <summary>
    /// Sağ sütun, yukarıdan aşağı ayrı kartlar: aktif iş emri, makine alarmları (kalan alan),
    /// son duruşlar ve vardiya OEE'si (vardiya düğmeleriyle).
    /// </summary>
    private Control CreateSideSection()
    {
        var column = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Margin = Padding.Empty,
            BackColor = HmiTheme.Background,
        };

        int kpiCardHeight = KpiPanel.PanelHeight + ShiftButtonRowHeight + (2 * HmiTheme.Spacing) + HmiTheme.ShadowOffset;

        column.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        column.RowStyles.Add(new RowStyle(SizeType.Absolute, WorkOrderPanel.PanelHeight + ContentPadding));
        column.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        column.RowStyles.Add(new RowStyle(SizeType.Absolute, DowntimeListPanel.PanelHeight + ContentPadding));
        column.RowStyles.Add(new RowStyle(SizeType.Absolute, kpiCardHeight + ContentPadding));

        var alarmCard = new CardPanel { Dock = DockStyle.Fill, Title = UiText.MachineAlarmsTitle };
        alarmCard.Controls.Add(_alarmListPanel);

        var kpiCard = new CardPanel { Dock = DockStyle.Fill };
        kpiCard.Controls.Add(_kpiPanel);
        kpiCard.Controls.Add(CreateShiftButtons());

        foreach (Control card in new Control[] { _workOrderPanel, alarmCard, _downtimeListPanel, kpiCard })
        {
            card.Margin = new Padding(ContentPadding / 2);
            column.Controls.Add(card);
        }

        return column;
    }

    private FlowLayoutPanel CreateShiftButtons()
    {
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = ShiftButtonRowHeight,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(HmiTheme.SpacingSmall, 0, 0, 0),
        };

        ConfigureShiftButton(_previousShiftButton, shiftOffset: -1);
        ConfigureShiftButton(_currentShiftButton, shiftOffset: 0);
        buttons.Controls.Add(_previousShiftButton);
        buttons.Controls.Add(_currentShiftButton);
        UpdateShiftButtons();

        return buttons;
    }

    private void ConfigureShiftButton(HmiButton button, int shiftOffset)
    {
        button.Click += async (_, _) =>
        {
            _kpiShiftOffset = shiftOffset;
            UpdateShiftButtons();
            _kpiPanel.ShowKpi(UiText.KpiLoading, oee: null);
            await ReloadKpiAsync();
        };
    }

    private void UpdateShiftButtons()
    {
        _previousShiftButton.Enabled = _kpiShiftOffset == 0;
        _currentShiftButton.Enabled = _kpiShiftOffset != 0;
    }

    private void ShowHeader(MachineSnapshot? machine) => _headerCard.ShowMachine(machine);

    private async Task ReloadKpiAsync()
    {
        if (_isLoadingKpi || _machineId is not { } machineId)
        {
            return;
        }

        _isLoadingKpi = true;
        int shiftOffset = _kpiShiftOffset;

        try
        {
            ShiftKpiReport report = await _kpiPresenter.LoadAsync(shiftOffset, CancellationToken.None);

            // Yükleme sürerken makine ya da vardiya değiştiyse sonuç kullanılmaz.
            if (_machineId != machineId || _kpiShiftOffset != shiftOffset)
            {
                return;
            }

            _kpiPanel.ShowKpi(UiText.MachineKpiTitle(UiText.DescribeShift(report.Period)), report.FindMachine(machineId));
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

    private async Task ReloadProductionAsync()
    {
        if (_isLoadingProduction || _machineId is not { } machineId)
        {
            return;
        }

        _isLoadingProduction = true;

        try
        {
            MachineProductionStatus status = await _productionPresenter.LoadAsync(machineId, CancellationToken.None);

            // Yükleme sürerken başka makineye geçildiyse sonuç kullanılmaz.
            if (_machineId != machineId)
            {
                return;
            }

            DateTime nowUtc = _productionPresenter.UtcNow;
            _workOrderPanel.ShowStatus(status, nowUtc);
            _downtimeListPanel.ShowDowntimes(status.RecentDowntimes, nowUtc);
        }
        catch (Exception)
        {
            // Bağlantı kopmuş olabilir; zamanlayıcı bir sonraki turda tekrar dener.
        }
        finally
        {
            _isLoadingProduction = false;
        }
    }

    private async Task ReloadTrendsAsync()
    {
        if (_isLoadingTrends || _machineId is not { } machineId)
        {
            return;
        }

        int[] tagIds = _processTagNames
            .Select(name => _snapshot.FindTag(machineId, name)?.Id)
            .OfType<int>()
            .ToArray();

        if (tagIds.Length == 0)
        {
            // Tag tanımları henüz yüklenmedi; bir sonraki görüntüde tekrar denenir.
            return;
        }

        _isLoadingTrends = true;

        try
        {
            IReadOnlyDictionary<int, IReadOnlyList<TagValue>> history =
                await _presenter.LoadTrendsAsync(tagIds, CancellationToken.None);

            // Yükleme sürerken başka makineye geçildiyse sonuç kullanılmaz.
            if (_machineId != machineId)
            {
                return;
            }

            for (int index = 0; index < _processTagNames.Length; index++)
            {
                int? tagId = _snapshot.FindTag(machineId, _processTagNames[index])?.Id;

                if (tagId is { } id && history.TryGetValue(id, out IReadOnlyList<TagValue>? values))
                {
                    _trendCharts[index].SetHistory(values);
                }
            }

            _trendsLoadedForMachineId = machineId;
        }
        catch (Exception)
        {
            // Bağlantı kopmuş olabilir; zamanlayıcı bir sonraki turda tekrar dener.
        }
        finally
        {
            _isLoadingTrends = false;
        }
    }
}
