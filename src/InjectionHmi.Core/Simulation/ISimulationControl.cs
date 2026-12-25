using InjectionHmi.Core.Machines;

namespace InjectionHmi.Core.Simulation;

/// <summary>
/// Simülasyonu demo sırasında yönetmek için: hız, arıza enjeksiyonu, makine durumu.
/// Metotlar herhangi bir thread'den çağrılabilir; değişiklikler bir sonraki turda uygulanır.
/// </summary>
public interface ISimulationControl
{
    bool IsEnabled { get; }

    double TimeScale { get; }

    bool IsDryerFaulty { get; }

    /// <param name="timeScale">1 gerçek zaman; 10, prosesin 10 kat hızlı ilerlemesi demektir.</param>
    void SetTimeScale(double timeScale);

    MachineFault GetMachineFault(int machineId);

    void SetMachineFault(int machineId, MachineFault fault);

    void SetDryerFault(bool isFaulty);

    void RequestMachineState(int machineId, MachineState state);
}
