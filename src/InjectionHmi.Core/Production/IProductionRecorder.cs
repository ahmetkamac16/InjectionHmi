using InjectionHmi.Core.Machines;

namespace InjectionHmi.Core.Production;

/// <summary>
/// Çevrimleri ve makine durum değişikliklerini oluştukları anda kalıcı hale getirir.
/// </summary>
public interface IProductionRecorder
{
    Task RecordCycleAsync(ProductionCycle cycle, CancellationToken cancellationToken);

    /// <summary>
    /// Makinenin durumunu değiştirir; açık durum kaydını kapatıp yenisini başlatır.
    /// </summary>
    /// <returns>Durum gerçekten değiştiyse true.</returns>
    Task<bool> ChangeMachineStateAsync(
        int machineId,
        MachineState newState,
        DateTime changedAtUtc,
        CancellationToken cancellationToken);
}
