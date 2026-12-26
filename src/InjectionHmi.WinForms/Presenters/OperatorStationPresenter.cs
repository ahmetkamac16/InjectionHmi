using InjectionHmi.Core.Common;
using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Users;
using InjectionHmi.Core.WorkOrders;
using InjectionHmi.WinForms.Hosting;

namespace InjectionHmi.WinForms.Presenters;

/// <summary>
/// Operatör istasyonu ekranının veri ve komutları: iş emri, duruşlar, vardiya OEE'si,
/// duruş sebebi atama ve manuel hurda girişi. Komutlar giriş yapmış kullanıcının adıyla ve
/// yetkisi kontrol edilerek kaydedilir.
/// </summary>
internal sealed class OperatorStationPresenter(
    IProductionStatusReader statusReader,
    IShiftKpiReader kpiReader,
    IDowntimeReasonReader reasonReader,
    IDowntimeService downtimeService,
    IScrapEntryService scrapEntryService,
    UserSessionContext sessionContext,
    IClock clock)
{
    public const int RefreshIntervalMilliseconds = 5_000;
    public const int RecentDowntimeCount = 5;

    private IReadOnlyList<DowntimeReasonSummary>? _reasons;

    public string OperatorName => sessionContext.DisplayName;

    public DateTime UtcNow => clock.UtcNow;

    public async Task<StationData> LoadAsync(int machineId, CancellationToken cancellationToken)
    {
        MachineProductionStatus status = await statusReader.GetMachineStatusAsync(
            machineId,
            RecentDowntimeCount,
            cancellationToken);

        ShiftKpiReport report = await kpiReader.GetReportAsync(0, cancellationToken);

        return new StationData(status, report.FindMachine(machineId), report);
    }

    /// <summary>Duruş sebepleri ana veridir; bir kez yüklenip saklanır.</summary>
    public async Task<IReadOnlyList<DowntimeReasonSummary>> GetReasonsAsync(CancellationToken cancellationToken) =>
        _reasons ??= await reasonReader.GetReasonsAsync(cancellationToken);

    public Task<Result> AssignReasonAsync(long downtimeEventId, int reasonId, CancellationToken cancellationToken) =>
        sessionContext.Has(Permission.EnterDowntimeReason)
            ? downtimeService.AssignReasonAsync(downtimeEventId, reasonId, sessionContext.UserName, cancellationToken)
            : Task.FromResult(Result.Failure(UserErrors.PermissionDenied));

    public Task<Result> RecordScrapAsync(
        int machineId,
        ScrapReason reason,
        int quantity,
        CancellationToken cancellationToken) =>
        sessionContext.Has(Permission.EnterManualScrap)
            ? scrapEntryService.RecordAsync(machineId, reason, quantity, sessionContext.UserName, cancellationToken)
            : Task.FromResult(Result.Failure(UserErrors.PermissionDenied));

    /// <summary>
    /// Sebep atanacak duruş: önce süren duruş (sebebi girilmiş olsa da değiştirilebilir),
    /// yoksa sebebi girilmemiş en son duruş.
    /// </summary>
    public static DowntimeSummary? SelectReasonTarget(IReadOnlyList<DowntimeSummary> recentDowntimes)
    {
        ArgumentNullException.ThrowIfNull(recentDowntimes);

        return recentDowntimes.FirstOrDefault(downtime => downtime.IsOpen)
            ?? recentDowntimes.FirstOrDefault(downtime => !downtime.HasReason);
    }
}

/// <summary>İstasyon ekranının bir yenilemede yüklenen verisi.</summary>
internal sealed record StationData(MachineProductionStatus Status, OeeResult? ShiftKpi, ShiftKpiReport Report);
