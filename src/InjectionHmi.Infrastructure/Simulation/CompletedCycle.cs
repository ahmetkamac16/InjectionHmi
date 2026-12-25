using InjectionHmi.Core.Production;

namespace InjectionHmi.Infrastructure.Simulation;

internal readonly record struct CompletedCycle(double CycleTimeSeconds, ScrapReason ScrapReason)
{
    public bool IsScrap => ScrapReason != ScrapReason.None;
}
