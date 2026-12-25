using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.WorkOrders;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence.Readers;

internal sealed class ProductionStatusReader(IDbContextFactory<HmiDbContext> contextFactory) : IProductionStatusReader
{
    public async Task<MachineProductionStatus> GetMachineStatusAsync(
        int machineId,
        int recentDowntimeCount,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(recentDowntimeCount);

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        List<WorkOrderSummary> openOrders = await (
                from order in context.WorkOrders.AsNoTracking()
                join product in context.Products.AsNoTracking() on order.ProductId equals product.Id
                where order.MachineId == machineId && order.Status != WorkOrderStatus.Completed
                orderby order.CreatedAt, order.Id
                select new WorkOrderSummary(
                    order.Id,
                    order.OrderNumber,
                    product.Code,
                    product.Name,
                    product.Material,
                    product.IdealCycleTimeSeconds,
                    order.PlannedQuantity,
                    order.GoodQuantity,
                    order.ScrapQuantity,
                    order.Status,
                    order.StartedAt))
            .ToListAsync(cancellationToken);

        var downtimeRows = await (
                from downtime in context.DowntimeEvents.AsNoTracking()
                    .Where(candidate => candidate.MachineId == machineId)
                    .OrderByDescending(candidate => candidate.StartedAt)
                    .Take(recentDowntimeCount)
                join reason in context.DowntimeReasons.AsNoTracking()
                    on downtime.ReasonId equals (int?)reason.Id into reasons
                from reason in reasons.DefaultIfEmpty()
                select new
                {
                    downtime.Id,
                    downtime.StartedAt,
                    downtime.EndedAt,
                    ReasonName = reason == null ? null : reason.Name,
                    Category = reason == null ? (DowntimeCategory?)null : reason.Category,
                })
            .ToListAsync(cancellationToken);

        DowntimeSummary[] recentDowntimes = downtimeRows
            .OrderByDescending(row => row.StartedAt)
            .Select(row => new DowntimeSummary(row.Id, row.StartedAt, row.EndedAt, row.ReasonName, row.Category))
            .ToArray();

        return new MachineProductionStatus(
            openOrders.FirstOrDefault(order => order.Status == WorkOrderStatus.Active),
            openOrders.FirstOrDefault(order => order.Status == WorkOrderStatus.Planned),
            recentDowntimes);
    }
}
