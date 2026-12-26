using System.Globalization;
using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Common;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Shifts;
using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Synchronization;

namespace InjectionHmi.WinForms.Localization;

/// <summary>
/// Arayüzde görünen tüm metinler bu sınıfta toplanır; kod içine metin dağıtılmaz.
/// </summary>
internal static class UiText
{
    private static readonly CultureInfo _culture = CultureInfo.GetCultureInfo("tr-TR");

    public const string MainWindowTitle = "Enjeksiyon Hattı HMI";

    public const string StartupErrorTitle = "Veritabanı hazır değil";

    public const string NotSynchronizedYet = "Son eşzamanlama: —";

    public const string SimulationMenu = "Simülasyon";

    public const string SimulationSpeedMenu = "Hız";

    public const string DryerFault = "Kurutucu arızası";

    public const string MachineFaultHeader = "Arıza senaryosu";

    public const string MachineStateHeader = "Makine durumu";

    public const string NoMachinesLoaded = "Makineler henüz yüklenmedi";

    public const string NoValue = "—";

    public const string UncertainValueMark = "?";

    public const string AboveHighLimit = "▲ üst sınırın üzerinde";

    public const string BelowLowLimit = "▼ alt sınırın altında";

    public const string NoActiveAlarms = "Aktif alarm yok";

    public const string LinePanelTitle = "Hat 1 · Vardiya ve ortak ekipman";

    public const string OverviewBreadcrumb = "Hat 1 · Genel bakış";

    public const string BreadcrumbSeparator = "›";

    public const string AlarmSummaryTitle = "Alarm özeti";

    public const string MachineAlarmsTitle = "Makine alarmları";

    public const string LineSource = "Hat";

    public const string AcknowledgeSelected = "Seçili alarmları onayla";

    public const string AcknowledgeAll = "Tüm alarmları onayla";

    public const string AcknowledgeFailed = "Onay kaydedilemedi; bağlantıyı kontrol edip tekrar deneyin.";

    public const string AlarmColumnPriority = "Öncelik";

    public const string AlarmColumnTime = "Zaman";

    public const string AlarmColumnSource = "Kaynak";

    public const string AlarmColumnMessage = "Alarm";

    public const string AlarmColumnValue = "Değer";

    public const string AlarmColumnState = "Durum";

    public const string AlarmColumnOperatorAction = "Operatör aksiyonu";

    public const string KpiLoading = "Vardiya verisi yükleniyor…";

    public const string KpiOee = "OEE";

    public const string KpiAvailability = "Kullanılabilirlik";

    public const string KpiPerformance = "Performans";

    public const string KpiQuality = "Kalite";

    public const string CurrentShiftButton = "Bu vardiya";

    public const string PreviousShiftButton = "◀ Önceki vardiya";

    public const string WorkOrderLoading = "İş emri yükleniyor…";

    public const string NoActiveWorkOrder = "Aktif iş emri yok";

    public const string RecentDowntimesTitle = "Son duruşlar";

    public const string NoDowntimes = "Kayıtlı duruş yok";

    public const string NoDowntimeReason = "Sebep girilmedi";

    public const string OperatorStationMenu = "Operatör istasyonu";

    public const string ReasonRequiredShort = "Duruş sebebi girin";

    public const string NoDowntimeWaiting = "Sebep bekleyen duruş yok";

    public const string SelectReasonForOpenDowntime = "Makine duruşta — sebep seçin";

    public const string OpenDowntimeTitle = "Süren duruş — sebebi değiştirmek için seçin";

    public const string SelectReasonForPastDowntime = "Sebebi girilmemiş duruş — sebep seçin";

    public const string ReasonSaved = "Duruş sebebi kaydedildi.";

    public const string ManualScrapTitle = "Manuel hurda girişi";

    public const string SaveScrap = "Hurda kaydet";

    public const string SelectScrapReason = "Önce hurda nedenini seçin.";

    public const string SaveFailed = "Kayıt yapılamadı; bağlantıyı kontrol edip tekrar deneyin.";

    public const string StationCycleTimeCaption = "Son çevrim süresi";

    public const string StationOeeCaption = "Vardiya OEE";

    public const string StationGoodCaption = "İyi parça";

    public const string StationScrapCaption = "Hurda";

    public const string ThisShift = "bu vardiya";

    public static string DescribeConnection(ConnectionStatus status) => status switch
    {
        ConnectionStatus.Connected => "Veritabanı: bağlı",
        ConnectionStatus.Disconnected => "Veritabanı: bağlantı yok",
        _ => "Veritabanı: bağlanıyor…",
    };

    public static string LastSynchronized(string localTime) => $"Son eşzamanlama: {localTime}";

    public static string TagCount(int count) => $"Tag: {count}";

    public static string ActiveAlarmCount(int count) => $"Aktif alarm: {count}";

    public static string TimeScale(double timeScale) =>
        timeScale.ToString("0.#", CultureInfo.InvariantCulture) + "×";

    public static string DescribeSimulation(bool isEnabled, double timeScale) =>
        isEnabled ? $"Simülasyon: açık ({TimeScale(timeScale)})" : "Simülasyon: kapalı";

    public static string DescribeFault(MachineFault fault) => fault switch
    {
        MachineFault.None => "Arıza yok",
        MachineFault.CheckValveWear => "Çek valf aşınması",
        MachineFault.MoldTemperatureControllerFailure => "Kalıp sıcaklık ünitesi (TCU) arızası",
        MachineFault.CoolingFailure => "Soğutma arızası",
        _ => fault.ToString(),
    };

    public static string DescribeMachineState(MachineState state) => state switch
    {
        MachineState.Running => "Çalışıyor",
        MachineState.Idle => "Boşta",
        MachineState.Setup => "Ayar",
        MachineState.Fault => "Arıza",
        _ => "Bilinmiyor",
    };

    public static string AlarmSummaryButton(int activeAlarmCount) =>
        activeAlarmCount > 0 ? $"Alarm özeti ({activeAlarmCount} aktif)" : "Alarm özeti";

    public static string AcknowledgedAlarmCount(int count) => $"{count} alarm onaylandı.";

    public static string MachineDetailHeader(string machineCode, string machineName, MachineState state) =>
        $"{machineCode}  ·  {machineName}  ·  {DescribeMachineState(state)}";

    public static string DescribePriority(AlarmPriority priority) => priority switch
    {
        AlarmPriority.High => "1 · Yüksek",
        AlarmPriority.Medium => "2 · Orta",
        _ => "3 · Düşük",
    };

    public static string DescribeAlarmState(AlarmState state) => state switch
    {
        AlarmState.ActiveUnacknowledged => "Aktif · onaysız",
        AlarmState.ActiveAcknowledged => "Aktif · onaylı",
        AlarmState.ClearedUnacknowledged => "Geçti · onaysız",
        _ => "Kapandı",
    };

    public static string MachineStateLabel(MachineState state) => $"Durum: {DescribeMachineState(state)}";

    public static string AdditionalAlarmCount(int count) => $"+{count}";

    /// <summary>Örn. "2. Vardiya · 26.12.2026 08:00–16:00".</summary>
    public static string DescribeShift(ShiftPeriod period) =>
        string.Create(
            _culture,
            $"{period.Shift.Name} · {period.StartLocal:dd.MM.yyyy HH:mm}–{period.EndLocal:HH:mm}");

    public static string LineKpiTitle(string shift) => $"Hat OEE · {shift}";

    public static string MachineKpiTitle(string shift) => $"Vardiya OEE · {shift}";

    public static string TileKpi(string oee, string availability, string performance, string quality) =>
        $"OEE {oee}  ·  K {availability}  ·  P {performance}  ·  Q {quality}";

    public static string ShiftGoodAndScrap(string goodParts, string scrapParts) =>
        $"Vardiya: iyi {goodParts}  ·  hurda {scrapParts}";

    public static string WorkOrderTitle(string orderNumber) => $"İş emri · {orderNumber}";

    public static string DescribeProduct(string productCode, string productName, string material) =>
        $"{productCode} {productName} ({material})";

    public static string WorkOrderQuantities(string good, string planned, string scrap, string remaining) =>
        $"İyi {good} / {planned}  ·  Hurda {scrap}  ·  Kalan {remaining}";

    public static string EstimatedFinish(string localTime) => $"Tahmini bitiş: {localTime}";

    public static string NextWorkOrder(string orderNumber, string productName, string plannedQuantity) =>
        $"Sıradaki: {orderNumber} · {productName} · {plannedQuantity} adet";

    /// <summary>Örn. "13:02–13:15"; duruş sürüyorsa "13:20–…".</summary>
    public static string TimeRange(string start, string? end) => $"{start}–{end ?? "…"}";

    /// <summary>Örn. "45 dk", "1 sa 05 dk".</summary>
    public static string DescribeDuration(TimeSpan duration)
    {
        int totalMinutes = Math.Max(0, (int)duration.TotalMinutes);
        return totalMinutes < 60
            ? $"{totalMinutes} dk"
            : string.Create(_culture, $"{totalMinutes / 60} sa {totalMinutes % 60:00} dk");
    }

    public static string DescribeDowntimeReason(string reasonName, bool isPlanned) =>
        isPlanned ? $"{reasonName} (planlı)" : reasonName;

    public static string OperatorStationBreadcrumb(string machineCode) => $"Operatör istasyonu · {machineCode}";

    public static string StationShiftAndOperator(string shift, string operatorName) => $"{shift}  ·  Operatör: {operatorName}";

    public static string StateSince(string localTime) => $"{localTime}'den beri";

    public static string GoodOfPlanned(string good, string planned) => $"{good} / {planned}";

    public static string TileWorkOrder(string orderNumber, string productName) => $"{orderNumber} · {productName}";

    public static string HeaderState(string state, string since) => $"{state}  ·  {since}";

    public static string StationOrderDetails(string scrap, string remaining, string estimatedFinish) =>
        $"Hurda {scrap}  ·  Kalan {remaining}  ·  Tahmini bitiş {estimatedFinish}";

    public static string DowntimeWithReason(string timeRange, string duration, string reasonName) =>
        $"{timeRange}  ·  {duration}  ·  Sebep: {reasonName}";

    public static string DowntimeWithoutReason(string timeRange, string duration) => $"{timeRange}  ·  {duration}";

    public static string TileKpiDetail(string availability, string performance, string quality) =>
        $"K {availability} · P {performance} · Q {quality}";

    public static string IdealCycleTime(string seconds) => $"İdeal {seconds} s";

    public static string ScrapSaved(string quantity, string reason) => $"{quantity} adet hurda kaydedildi ({reason}).";

    public static string DescribeScrapReason(ScrapReason reason) => reason switch
    {
        ScrapReason.ShortShot => "Eksik baskı",
        ScrapReason.Flash => "Çapak",
        ScrapReason.SinkMark => "Çökme izi",
        ScrapReason.Splay => "Gümüş çizgi",
        ScrapReason.Other => "Diğer",
        _ => "—",
    };

    /// <summary>Operatör istasyonundaki komutların iş kuralı hataları.</summary>
    public static string DescribeStationError(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        if (error == ScrapErrors.ExceedsGoodQuantity)
        {
            return "Adet, aktif iş emrindeki iyi parça sayısından fazla.";
        }

        if (error == ScrapErrors.InvalidQuantity)
        {
            return $"Adet 1 ile {ManualScrapEntry.MaxQuantity} arasında olmalı.";
        }

        if (error == ScrapErrors.InvalidReason)
        {
            return SelectScrapReason;
        }

        if (error == DowntimeErrors.NotFound || error == ScrapErrors.MachineNotFound)
        {
            return "Kayıt bulunamadı; ekran yenileniyor.";
        }

        if (error == DowntimeErrors.ReasonNotFound)
        {
            return "Seçilen sebep tanımlı değil.";
        }

        return SaveFailed;
    }

    public static string ShiftProductionCounts(string totalParts, string goodParts, string scrapParts) =>
        $"Toplam {totalParts}  ·  İyi {goodParts}  ·  Hurda {scrapParts}";

    public static string AlarmBannerMessage(string? machineCode, string message, string operatorAction)
    {
        string source = machineCode ?? "Hat";
        return $"{source}  ·  {message}  —  {operatorAction}";
    }

    public static string AlarmBannerDetails(string raisedAt, bool isUnacknowledged, int otherAlarmCount)
    {
        string acknowledgement = isUnacknowledged ? "ONAYSIZ" : "onaylandı";
        string others = otherAlarmCount > 0 ? $"  ·  +{otherAlarmCount} alarm" : string.Empty;
        return $"{raisedAt}  ·  {acknowledgement}{others}";
    }

    public static string MachineMenu(string machineCode, MachineState state) =>
        $"{machineCode} ({DescribeMachineState(state)})";

    public static string DescribeStartupError(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        if (error == SynchronizationErrors.PendingMigrations)
        {
            return "Veritabanı şeması güncel değil.\n\nProje klasöründe şu komutu çalıştırın:\n"
                + "dotnet ef database update -p src/InjectionHmi.Infrastructure -s src/InjectionHmi.WinForms";
        }

        if (error == SynchronizationErrors.ChangeTrackingDisabled)
        {
            return "Veritabanında Change Tracking açık değil.\n\n"
                + "Tüm migration'ların uygulandığından emin olun (dotnet ef database update).";
        }

        return "Veritabanına bağlanılamadı.\n\n"
            + "SQL Server LocalDB'nin kurulu olduğunu ve appsettings.json içindeki "
            + "bağlantı bilgisinin doğru olduğunu kontrol edin.";
    }
}
