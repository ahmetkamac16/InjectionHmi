using InjectionHmi.Core.Machines;

namespace InjectionHmi.Core.Synchronization;

public sealed record MachineSnapshot(
    int Id,
    string Code,
    string Name,
    MachineState State,
    DateTime StateChangedAt);
