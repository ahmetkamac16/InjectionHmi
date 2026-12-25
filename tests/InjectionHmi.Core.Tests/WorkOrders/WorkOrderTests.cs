using InjectionHmi.Core.Common;
using InjectionHmi.Core.WorkOrders;

namespace InjectionHmi.Core.Tests.WorkOrders;

public sealed class WorkOrderTests
{
    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_IsPlanned()
    {
        WorkOrder order = CreateOrder(plannedQuantity: 100);

        Assert.Equal(WorkOrderStatus.Planned, order.Status);
        Assert.Equal(100, order.RemainingQuantity);
        Assert.Null(order.StartedAt);
    }

    [Fact]
    public void Start_PlannedOrder_BecomesActive()
    {
        WorkOrder order = CreateOrder(plannedQuantity: 100);

        Result result = order.Start(_now);

        Assert.True(result.IsSuccess);
        Assert.Equal(WorkOrderStatus.Active, order.Status);
        Assert.Equal(_now, order.StartedAt);
    }

    [Fact]
    public void Start_ActiveOrder_Fails()
    {
        WorkOrder order = CreateOrder(plannedQuantity: 100);
        order.Start(_now);

        Result result = order.Start(_now.AddMinutes(1));

        Assert.Equal(WorkOrderErrors.NotPlanned, result.Error);
    }

    [Fact]
    public void RecordCycle_CountsGoodAndScrapSeparately()
    {
        WorkOrder order = CreateOrder(plannedQuantity: 2);
        order.Start(_now);

        order.RecordCycle(isScrap: false);
        order.RecordCycle(isScrap: true);

        Assert.Equal(1, order.GoodQuantity);
        Assert.Equal(1, order.ScrapQuantity);
        Assert.Equal(1, order.RemainingQuantity);
        Assert.False(order.IsQuantityReached);
    }

    [Fact]
    public void RecordCycle_PlannedOrder_Throws()
    {
        WorkOrder order = CreateOrder(plannedQuantity: 10);

        Assert.Throws<InvalidOperationException>(() => order.RecordCycle(isScrap: false));
    }

    [Fact]
    public void Complete_PlannedOrder_Fails()
    {
        WorkOrder order = CreateOrder(plannedQuantity: 10);

        Result result = order.Complete(_now);

        Assert.Equal(WorkOrderErrors.NotActive, result.Error);
    }

    private static WorkOrder CreateOrder(int plannedQuantity) =>
        WorkOrder.Create("IE-00001", machineId: 1, productId: 1, plannedQuantity, _now);
}
