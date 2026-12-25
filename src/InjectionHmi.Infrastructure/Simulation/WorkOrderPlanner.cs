using InjectionHmi.Core.WorkOrders;
using InjectionHmi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Sentetik üretim planlaması: her makinede bir aktif ve en az bir sıradaki iş emri olmasını
/// sağlar. Gerçek bir tesiste bu iş ERP/planlama sisteminindir; burada simülasyonun parçasıdır.
/// </summary>
internal sealed class WorkOrderPlanner(Random random)
{
    private const int QuantityStep = 50;
    private const int MinimumQuantitySteps = 5;
    private const int MaximumQuantitySteps = 12;

    /// <summary>
    /// Eksik iş emirlerini oluşturur ve kaydeder.
    /// </summary>
    /// <returns>Makine başına aktif ve sıradaki iş emri (kaydedilmiş, Id'leri dolu).</returns>
    public async Task<IReadOnlyDictionary<int, MachineOrders>> EnsureQueueAsync(
        HmiDbContext context,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        int[] machineIds = await context.Machines
            .AsNoTracking()
            .OrderBy(machine => machine.Id)
            .Select(machine => machine.Id)
            .ToArrayAsync(cancellationToken);

        int[] productIds = await context.Products
            .AsNoTracking()
            .OrderBy(product => product.Id)
            .Select(product => product.Id)
            .ToArrayAsync(cancellationToken);

        var result = new Dictionary<int, MachineOrders>();

        if (productIds.Length == 0)
        {
            return result;
        }

        List<WorkOrder> openOrders = await context.WorkOrders
            .Where(order => order.Status != WorkOrderStatus.Completed)
            .OrderBy(order => order.CreatedAt)
            .ThenBy(order => order.Id)
            .ToListAsync(cancellationToken);

        int orderCount = await context.WorkOrders.CountAsync(cancellationToken);

        foreach (int machineId in machineIds)
        {
            WorkOrder? activeOrder = openOrders.FirstOrDefault(
                order => order.MachineId == machineId && order.Status == WorkOrderStatus.Active);

            Queue<WorkOrder> plannedOrders = new(openOrders.Where(
                order => order.MachineId == machineId && order.Status == WorkOrderStatus.Planned));

            if (activeOrder is null)
            {
                activeOrder = plannedOrders.Count > 0
                    ? plannedOrders.Dequeue()
                    : AddOrder(context, machineId, productIds, nowUtc, ++orderCount);

                activeOrder.Start(nowUtc);
            }

            WorkOrder nextOrder = plannedOrders.Count > 0
                ? plannedOrders.Peek()
                : AddOrder(context, machineId, productIds, nowUtc, ++orderCount);

            result[machineId] = new MachineOrders(activeOrder, nextOrder);
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    private WorkOrder AddOrder(HmiDbContext context, int machineId, int[] productIds, DateTime nowUtc, int orderNumber)
    {
        int productId = productIds[random.Next(productIds.Length)];
        int quantity = random.Next(MinimumQuantitySteps, MaximumQuantitySteps + 1) * QuantityStep;

        WorkOrder order = WorkOrder.Create($"IE-{orderNumber:00000}", machineId, productId, quantity, nowUtc);
        context.WorkOrders.Add(order);
        return order;
    }
}

/// <summary>Bir makinenin aktif ve sıradaki iş emri.</summary>
internal sealed record MachineOrders(WorkOrder Active, WorkOrder Next);
