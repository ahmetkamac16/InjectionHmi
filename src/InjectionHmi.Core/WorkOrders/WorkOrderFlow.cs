using InjectionHmi.Core.Production;

namespace InjectionHmi.Core.WorkOrders;

/// <summary>
/// Çevrimlerin iş emirlerine işlenmesi: çevrim aktif iş emrine bağlanır; istenen iyi parça
/// adedine ulaşılınca iş emri kapanır ve makinenin sıradaki planlı iş emri başlar.
/// </summary>
public static class WorkOrderFlow
{
    /// <returns>Bu çevrimle başlatılan sıradaki iş emri; başlatılmadıysa null.</returns>
    public static WorkOrder? RecordCycle(WorkOrder activeOrder, ProductionCycle cycle, WorkOrder? nextPlannedOrder)
    {
        ArgumentNullException.ThrowIfNull(activeOrder);
        ArgumentNullException.ThrowIfNull(cycle);

        if (activeOrder.MachineId != cycle.MachineId)
        {
            throw new ArgumentException("The cycle belongs to another machine.", nameof(cycle));
        }

        cycle.AssignToWorkOrder(activeOrder.Id);
        activeOrder.RecordCycle(cycle.IsScrap);

        if (!activeOrder.IsQuantityReached)
        {
            return null;
        }

        activeOrder.Complete(cycle.CycleEnd);

        if (nextPlannedOrder is null
            || nextPlannedOrder.MachineId != activeOrder.MachineId
            || nextPlannedOrder.Start(cycle.CycleEnd).IsFailure)
        {
            return null;
        }

        return nextPlannedOrder;
    }
}
