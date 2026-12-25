using System.ComponentModel;
using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Machines;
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
    private const int HeaderHeight = 44;
    private const int GaugeColumnWidth = 340;
    private const int RowHeight = 96;
    private const int ContentPadding = 12;
    private const int SectionTitleHeight = 28;
    private const int TrendRefreshIntervalMilliseconds = 10_000;
    private const int ShiftButtonHeight = 30;
    private const int ShiftButtonWidth = 150;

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
    private readonly Label _headerLabel = new();
    private readonly KpiPanel _kpiPanel = new() { Dock = DockStyle.Bottom };
    private readonly Button _previousShiftButton = new();
    private readonly Button _currentShiftButton = new();
    private readonly ShiftKpiPresenter _kpiPresenter;
    private readonly ProductionStatusPresenter _productionPresenter;
    private readonly WorkOrderPanel _workOrderPanel = new() { Dock = DockStyle.Top };
    private readonly DowntimeListPanel _downtimeListPanel = new() { Dock = DockStyle.Bottom };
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
        _gauges = _processTagNames.Select(_ => new ContextGauge { Dock = DockStyle.Fill }).ToArray();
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
        _headerLabel.Dock = DockStyle.Top;
        _headerLabel.Height = HeaderHeight;
        _headerLabel.Font = HmiTheme.TitleFont;
        _headerLabel.ForeColor = HmiTheme.TextPrimary;
        _headerLabel.BackColor = HmiTheme.Background;
        _headerLabel.Padding = new Padding(ContentPadding, 0, 0, 0);
        _headerLabel.TextAlign = ContentAlignment.MiddleLeft;
        return _headerLabel;
    }

    private Control CreateBody()
    {
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(ContentPadding),
            BackColor = HmiTheme.Background,
        };

        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        body.Controls.Add(CreateProcessSection(), 0, 0);
        body.Controls.Add(CreateAlarmSection(), 1, 0);

        return body;
    }

    private Control CreateProcessSection()
    {
        var scrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = HmiTheme.Background };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            RowCount = _processTagNames.Length,
            Height = _processTagNames.Length * RowHeight,
            BackColor = HmiTheme.Background,
        };

        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, GaugeColumnWidth));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int index = 0; index < _processTagNames.Length; index++)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
            grid.Controls.Add(_gauges[index], 0, index);
            grid.Controls.Add(_trendCharts[index], 1, index);
        }

        scrollPanel.Controls.Add(grid);
        return scrollPanel;
    }

    private Control CreateAlarmSection()
    {
        var section = new Panel { Dock = DockStyle.Fill, BackColor = HmiTheme.Surface, Padding = new Padding(1) };

        var title = new Label
        {
            Text = UiText.MachineAlarmsTitle,
            Dock = DockStyle.Top,
            Height = SectionTitleHeight,
            Font = HmiTheme.CaptionBoldFont,
            ForeColor = HmiTheme.TextPrimary,
            Padding = new Padding(ContentPadding / 2, 0, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft,
        };

        // Dock sırası: sonra eklenen dışta yerleşir. Yukarıdan aşağı: iş emri, alarm başlığı,
        // alarm listesi (kalan alan), son duruşlar, vardiya OEE'si, vardiya düğmeleri.
        section.Controls.Add(_alarmListPanel);
        section.Controls.Add(_downtimeListPanel);
        section.Controls.Add(_kpiPanel);
        section.Controls.Add(CreateShiftButtons());
        section.Controls.Add(title);
        section.Controls.Add(_workOrderPanel);
        return section;
    }

    private FlowLayoutPanel CreateShiftButtons()
    {
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = ShiftButtonHeight + 8,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(ContentPadding / 2, 4, 0, 0),
            BackColor = HmiTheme.Surface,
        };

        ConfigureShiftButton(_previousShiftButton, UiText.PreviousShiftButton, shiftOffset: -1);
        ConfigureShiftButton(_currentShiftButton, UiText.CurrentShiftButton, shiftOffset: 0);
        buttons.Controls.Add(_previousShiftButton);
        buttons.Controls.Add(_currentShiftButton);
        UpdateShiftButtons();

        return buttons;
    }

    private void ConfigureShiftButton(Button button, string text, int shiftOffset)
    {
        button.Text = text;
        button.Size = new Size(ShiftButtonWidth, ShiftButtonHeight);
        button.Font = HmiTheme.CaptionFont;
        button.FlatStyle = FlatStyle.System;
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

    private void ShowHeader(MachineSnapshot? machine)
    {
        _headerLabel.Text = machine is null ? UiText.NoValue : UiText.MachineDetailHeader(machine.Code, machine.Name, machine.State);
        _headerLabel.ForeColor = machine?.State == MachineState.Fault ? HmiTheme.Abnormal : HmiTheme.TextPrimary;
    }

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
