using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Tags;

namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Hattın tamamı: makineler ve merkezi kurutucu.
/// </summary>
internal sealed class SimulatedLine(IReadOnlyList<SimulatedMachine> machines, DryerModel dryer, int dryerDewPointTagId)
{
    public IReadOnlyList<SimulatedMachine> Machines { get; } = machines;

    public LineTick Advance(
        double simulatedSeconds,
        DateTime timestampUtc,
        IReadOnlyDictionary<int, MachineFault> machineFaults,
        IReadOnlyDictionary<int, MachineState> requestedStates,
        bool isDryerFaulty)
    {
        dryer.IsFaulty = isDryerFaulty;
        dryer.Advance(simulatedSeconds);

        var samples = new List<TagSample>();
        var cycles = new List<ProductionCycle>();
        var stateChanges = new List<MachineStateChange>();

        foreach (SimulatedMachine machine in Machines)
        {
            machine.Model.SetFault(machineFaults.GetValueOrDefault(machine.MachineId, MachineFault.None));

            if (requestedStates.TryGetValue(machine.MachineId, out MachineState requestedState)
                && machine.Model.State != requestedState)
            {
                machine.Model.SetState(requestedState);
                stateChanges.Add(new MachineStateChange(machine.MachineId, requestedState));
            }

            foreach (CompletedCycle cycle in machine.Model.Advance(simulatedSeconds, dryer.DewPoint))
            {
                cycles.Add(CreateProductionCycle(machine.MachineId, timestampUtc, cycle));
            }

            samples.AddRange(machine.CreateSamples(timestampUtc));
        }

        samples.Add(new TagSample(dryerDewPointTagId, new TagValue(dryer.DewPoint, timestampUtc, DataQuality.Good)));

        return new LineTick(samples, cycles, stateChanges);
    }

    private static ProductionCycle CreateProductionCycle(int machineId, DateTime timestampUtc, CompletedCycle cycle) =>
        cycle.IsScrap
            ? ProductionCycle.CreateScrap(machineId, timestampUtc, cycle.CycleTimeSeconds, cycle.ScrapReason)
            : ProductionCycle.CreateGood(machineId, timestampUtc, cycle.CycleTimeSeconds);
}
