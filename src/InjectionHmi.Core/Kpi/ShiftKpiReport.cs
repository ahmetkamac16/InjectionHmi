using InjectionHmi.Core.Shifts;

namespace InjectionHmi.Core.Kpi;

/// <summary>
/// Bir vardiyanın makine ve hat bazında OEE raporu.
/// </summary>
public sealed record ShiftKpiReport(
    ShiftPeriod Period,
    DateTime CalculatedAtUtc,
    IReadOnlyList<MachineKpi> Machines,
    OeeResult Line)
{
    public OeeResult? FindMachine(int machineId) =>
        Machines.FirstOrDefault(machine => machine.MachineId == machineId)?.Oee;
}
