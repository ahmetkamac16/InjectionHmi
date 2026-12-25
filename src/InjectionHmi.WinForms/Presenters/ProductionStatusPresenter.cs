using InjectionHmi.Core.Common;
using InjectionHmi.Core.WorkOrders;

namespace InjectionHmi.WinForms.Presenters;

/// <summary>
/// Makinenin aktif iş emrini ve son duruşlarını yükler.
/// </summary>
internal sealed class ProductionStatusPresenter(IProductionStatusReader statusReader, IClock clock)
{
    public const int RecentDowntimeCount = 5;

    public DateTime UtcNow => clock.UtcNow;

    public Task<MachineProductionStatus> LoadAsync(int machineId, CancellationToken cancellationToken) =>
        statusReader.GetMachineStatusAsync(machineId, RecentDowntimeCount, cancellationToken);
}
