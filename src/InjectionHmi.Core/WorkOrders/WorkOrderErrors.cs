using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.WorkOrders;

public static class WorkOrderErrors
{
    public static readonly Error NotPlanned = new(
        "WorkOrder.NotPlanned",
        "Only a planned work order can be started.");

    public static readonly Error NotActive = new(
        "WorkOrder.NotActive",
        "Only an active work order can be completed.");
}
