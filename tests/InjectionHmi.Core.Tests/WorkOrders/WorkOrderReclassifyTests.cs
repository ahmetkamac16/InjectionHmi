using InjectionHmi.Core.Common;
using InjectionHmi.Core.WorkOrders;

namespace InjectionHmi.Core.Tests.WorkOrders;

public sealed class WorkOrderReclassifyTests
{
    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ReclassifyAsScrap_MovesGoodPartsToScrap()
    {
        WorkOrder order = CreateActiveOrderWithGoodParts(5);

        Result result = order.ReclassifyAsScrap(2);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, order.GoodQuantity);
        Assert.Equal(2, order.ScrapQuantity);
    }

    [Fact]
    public void ReclassifyAsScrap_MoreThanGoodParts_Fails()
    {
        WorkOrder order = CreateActiveOrderWithGoodParts(1);

        Result result = order.ReclassifyAsScrap(2);

        Assert.Equal(WorkOrderErrors.NotEnoughGoodParts, result.Error);
        Assert.Equal(1, order.GoodQuantity);
    }

    [Fact]
    public void ReclassifyAsScrap_PlannedOrder_Fails()
    {
        WorkOrder order = WorkOrder.Create("IE-00001", 1, 1, 10, _now);

        Result result = order.ReclassifyAsScrap(1);

        Assert.Equal(WorkOrderErrors.NotActive, result.Error);
    }

    private static WorkOrder CreateActiveOrderWithGoodParts(int goodParts)
    {
        WorkOrder order = WorkOrder.Create("IE-00001", 1, 1, 100, _now);
        order.Start(_now);

        for (int index = 0; index < goodParts; index++)
        {
            order.RecordCycle(isScrap: false);
        }

        return order;
    }
}
