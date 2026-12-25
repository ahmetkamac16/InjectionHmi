using InjectionHmi.Core.Downtime;

namespace InjectionHmi.Core.WorkOrders;

/// <summary>
/// Bir makinenin üretim durumu: aktif ve sıradaki iş emri ile son duruşlar.
/// </summary>
public sealed record MachineProductionStatus(
    WorkOrderSummary? ActiveOrder,
    WorkOrderSummary? NextOrder,
    IReadOnlyList<DowntimeSummary> RecentDowntimes)
{
    public static MachineProductionStatus Empty { get; } = new(null, null, []);
}
