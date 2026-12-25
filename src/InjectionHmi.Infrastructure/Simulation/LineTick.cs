using InjectionHmi.Core.Production;
using InjectionHmi.Core.Tags;

namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Bir simülasyon turunun veritabanına yazılacak sonucu.
/// </summary>
internal sealed record LineTick(
    IReadOnlyList<TagSample> Samples,
    IReadOnlyList<ProductionCycle> Cycles,
    IReadOnlyList<MachineStateChange> StateChanges);
