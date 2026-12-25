namespace InjectionHmi.Core.WorkOrders;

/// <summary>
/// Makinenin iş emri ve duruş bilgisini veritabanından okur.
/// </summary>
public interface IProductionStatusReader
{
    Task<MachineProductionStatus> GetMachineStatusAsync(
        int machineId,
        int recentDowntimeCount,
        CancellationToken cancellationToken);
}
