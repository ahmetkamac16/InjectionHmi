using InjectionHmi.Core.Machines;

namespace InjectionHmi.Infrastructure.Simulation;

internal readonly record struct MachineStateChange(int MachineId, MachineState State);
