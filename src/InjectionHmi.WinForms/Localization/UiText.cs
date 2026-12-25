using System.Globalization;
using InjectionHmi.Core.Common;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Synchronization;

namespace InjectionHmi.WinForms.Localization;

/// <summary>
/// Arayüzde görünen tüm metinler bu sınıfta toplanır; kod içine metin dağıtılmaz.
/// </summary>
internal static class UiText
{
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

    public const string LinePanelTitle = "Hat 1 · Ortak ekipman";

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

    public static string MachineStateLabel(MachineState state) => $"Durum: {DescribeMachineState(state)}";

    public static string AdditionalAlarmCount(int count) => $"+{count}";

    public static string ProductionCounters(string goodParts, string scrapParts, string scrapRate) =>
        $"İyi: {goodParts}  ·  Hurda: {scrapParts}  ·  Hurda oranı: {scrapRate}";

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
