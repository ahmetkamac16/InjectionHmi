using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.WorkOrders;

public static class WorkOrderErrors
{
    public static readonly Error NotPlanned = new(
        "WorkOrder.NotPlanned",
        "Only a planned work order can be started.");

    public static readonly Error NotActive = new(
        "WorkOrder.NotActive",
        "The work order is not active.");

    public static readonly Error NotEnoughGoodParts = new(
        "WorkOrder.NotEnoughGoodParts",
        "The work order does not have that many good parts.");
}
