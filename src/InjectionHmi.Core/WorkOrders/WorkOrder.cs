using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.WorkOrders;

/// <summary>
/// Bir makinede belirli bir üründen belirli miktarda üretim talebi.
/// Akış: Planlandı → Aktif → Tamamlandı. Bir makinede aynı anda tek aktif iş emri olur.
/// </summary>
public sealed class WorkOrder
{
    // EF Core için
    private WorkOrder()
    {
    }

    public int Id { get; private set; }

    /// <summary>İş emri numarası, örn. "IE-00012".</summary>
    public string OrderNumber { get; private set; } = string.Empty;

    public int MachineId { get; private set; }

    public int ProductId { get; private set; }

    /// <summary>Üretilmesi istenen iyi parça adedi.</summary>
    public int PlannedQuantity { get; private set; }

    public int GoodQuantity { get; private set; }

    public int ScrapQuantity { get; private set; }

    public WorkOrderStatus Status { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? StartedAt { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public int RemainingQuantity => Math.Max(0, PlannedQuantity - GoodQuantity);

    public bool IsQuantityReached => GoodQuantity >= PlannedQuantity;

    public static WorkOrder Create(
        string orderNumber,
        int machineId,
        int productId,
        int plannedQuantity,
        DateTime createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(machineId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(productId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(plannedQuantity);

        return new WorkOrder
        {
            OrderNumber = orderNumber,
            MachineId = machineId,
            ProductId = productId,
            PlannedQuantity = plannedQuantity,
            Status = WorkOrderStatus.Planned,
            CreatedAt = createdAtUtc,
        };
    }

    public Result Start(DateTime startedAtUtc)
    {
        if (Status != WorkOrderStatus.Planned)
        {
            return Result.Failure(WorkOrderErrors.NotPlanned);
        }

        Status = WorkOrderStatus.Active;
        StartedAt = startedAtUtc;
        return Result.Success();
    }

    /// <summary>Tamamlanan bir çevrimi iş emrinin adetlerine işler.</summary>
    public void RecordCycle(bool isScrap)
    {
        if (Status != WorkOrderStatus.Active)
        {
            throw new InvalidOperationException("Cycles can only be recorded on an active work order.");
        }

        if (isScrap)
        {
            ScrapQuantity++;
        }
        else
        {
            GoodQuantity++;
        }
    }

    /// <summary>
    /// Makinenin iyi saydığı parçaların bir kısmını hurdaya çevirir (operatörün elle girdiği hurda).
    /// </summary>
    public Result ReclassifyAsScrap(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        if (Status != WorkOrderStatus.Active)
        {
            return Result.Failure(WorkOrderErrors.NotActive);
        }

        if (quantity > GoodQuantity)
        {
            return Result.Failure(WorkOrderErrors.NotEnoughGoodParts);
        }

        GoodQuantity -= quantity;
        ScrapQuantity += quantity;
        return Result.Success();
    }

    public Result Complete(DateTime completedAtUtc)
    {
        if (Status != WorkOrderStatus.Active)
        {
            return Result.Failure(WorkOrderErrors.NotActive);
        }

        Status = WorkOrderStatus.Completed;
        CompletedAt = completedAtUtc;
        return Result.Success();
    }
}
