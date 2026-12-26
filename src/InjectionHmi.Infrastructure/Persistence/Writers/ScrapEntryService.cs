using InjectionHmi.Core.Common;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.WorkOrders;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence.Writers;

internal sealed class ScrapEntryService(IDbContextFactory<HmiDbContext> contextFactory, IClock clock) : IScrapEntryService
{
    public async Task<Result> RecordAsync(
        int machineId,
        ScrapReason reason,
        int quantity,
        string recordedBy,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedBy);

        if (reason == ScrapReason.None || !Enum.IsDefined(reason))
        {
            return Result.Failure(ScrapErrors.InvalidReason);
        }

        if (!ManualScrapEntry.IsValidQuantity(quantity))
        {
            return Result.Failure(ScrapErrors.InvalidQuantity);
        }

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        if (!await context.Machines.AnyAsync(machine => machine.Id == machineId, cancellationToken))
        {
            return Result.Failure(ScrapErrors.MachineNotFound);
        }

        WorkOrder? activeOrder = await context.WorkOrders
            .Where(order => order.MachineId == machineId && order.Status == WorkOrderStatus.Active)
            .OrderByDescending(order => order.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (activeOrder is not null && activeOrder.ReclassifyAsScrap(quantity).IsFailure)
        {
            return Result.Failure(ScrapErrors.ExceedsGoodQuantity);
        }

        context.ManualScrapEntries.Add(ManualScrapEntry.Create(
            machineId,
            activeOrder?.Id,
            reason,
            quantity,
            recordedBy,
            clock.UtcNow));

        // Hurda girişi ve iş emri adetleri tek transaction içinde yazılır.
        await context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
