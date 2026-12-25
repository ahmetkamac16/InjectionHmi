namespace InjectionHmi.Core.Machines;

public static class MachineStateExtensions
{
    /// <summary>
    /// Makine bu durumdayken duruş kaydı açık tutulur. "Bilinmiyor" (bağlantı yok, uygulama
    /// kapalı) duruş sayılmaz; o süre için bilgi yoktur.
    /// </summary>
    public static bool IsStopped(this MachineState state) =>
        state is MachineState.Idle or MachineState.Setup or MachineState.Fault;
}
