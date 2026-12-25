using System.Reflection;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.WorkOrders;

namespace InjectionHmi.Core.Tests.WorkOrders;

public sealed class WorkOrderFlowTests
{
    private const int MachineId = 1;

    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void RecordCycle_BelowQuantity_AssignsCycleAndKeepsOrderActive()
    {
        WorkOrder active = CreateActiveOrder(id: 7, plannedQuantity: 2);
        ProductionCycle cycle = ProductionCycle.CreateGood(MachineId, _now, 28);

        WorkOrder? started = WorkOrderFlow.RecordCycle(active, cycle, nextPlannedOrder: null);

        Assert.Null(started);
        Assert.Equal(7, cycle.WorkOrderId);
        Assert.Equal(WorkOrderStatus.Active, active.Status);
    }

    [Fact]
    public void RecordCycle_QuantityReached_CompletesOrderAndStartsNext()
    {
        WorkOrder active = CreateActiveOrder(id: 7, plannedQuantity: 1);
        WorkOrder next = WithId(WorkOrder.Create("IE-00008", MachineId, productId: 2, plannedQuantity: 50, _now), 8);
        ProductionCycle cycle = ProductionCycle.CreateGood(MachineId, _now.AddSeconds(28), 28);

        WorkOrder? started = WorkOrderFlow.RecordCycle(active, cycle, next);

        Assert.Same(next, started);
        Assert.Equal(WorkOrderStatus.Completed, active.Status);
        Assert.Equal(cycle.CycleEnd, active.CompletedAt);
        Assert.Equal(WorkOrderStatus.Active, next.Status);
    }

    [Fact]
    public void RecordCycle_ScrapDoesNotCompleteOrder()
    {
        WorkOrder active = CreateActiveOrder(id: 7, plannedQuantity: 1);
        ProductionCycle cycle = ProductionCycle.CreateScrap(MachineId, _now, 28, ScrapReason.ShortShot);

        WorkOrderFlow.RecordCycle(active, cycle, nextPlannedOrder: null);

        Assert.Equal(WorkOrderStatus.Active, active.Status);
        Assert.Equal(1, active.ScrapQuantity);
    }

    [Fact]
    public void RecordCycle_CycleOfAnotherMachine_Throws()
    {
        WorkOrder active = CreateActiveOrder(id: 7, plannedQuantity: 1);
        ProductionCycle cycle = ProductionCycle.CreateGood(machineId: 2, _now, 28);

        Assert.Throws<ArgumentException>(() => WorkOrderFlow.RecordCycle(active, cycle, nextPlannedOrder: null));
    }

    private static WorkOrder CreateActiveOrder(int id, int plannedQuantity)
    {
        WorkOrder order = WithId(WorkOrder.Create("IE-00007", MachineId, productId: 1, plannedQuantity, _now), id);
        order.Start(_now);
        return order;
    }

    // Id normalde veritabanı tarafından verilir; testte elle atanır.
    private static WorkOrder WithId(WorkOrder order, int id)
    {
        typeof(WorkOrder)
            .GetProperty(nameof(WorkOrder.Id), BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(order, id);

        return order;
    }
}
