using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.WorkOrders;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence.Writers;

internal sealed class ProductionRecorder(IDbContextFactory<HmiDbContext> contextFactory) : IProductionRecorder
{
    public async Task RecordCycleAsync(ProductionCycle cycle, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(cycle);

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        List<WorkOrder> openOrders = await context.WorkOrders
            .Where(order => order.MachineId == cycle.MachineId && order.Status != WorkOrderStatus.Completed)
            .OrderBy(order => order.CreatedAt)
            .ThenBy(order => order.Id)
            .ToListAsync(cancellationToken);

        WorkOrder? activeOrder = openOrders.FirstOrDefault(order => order.Status == WorkOrderStatus.Active);

        if (activeOrder is not null)
        {
            WorkOrder? nextOrder = openOrders.FirstOrDefault(order => order.Status == WorkOrderStatus.Planned);
            WorkOrderFlow.RecordCycle(activeOrder, cycle, nextOrder);
        }

        // Çevrim, iş emri adetleri ve olası iş emri geçişi tek transaction içinde yazılır.
        context.ProductionCycles.Add(cycle);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ChangeMachineStateAsync(
        int machineId,
        MachineState newState,
        DateTime changedAtUtc,
        CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        Machine machine = await context.Machines.SingleOrDefaultAsync(m => m.Id == machineId, cancellationToken)
            ?? throw new InvalidOperationException($"Machine {machineId} does not exist.");

        if (!machine.ChangeState(newState, changedAtUtc))
        {
            return false;
        }

        MachineStateLog? openLog = await context.MachineStateLogs
            .Where(log => log.MachineId == machineId && log.EndedAt == null)
            .OrderByDescending(log => log.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

        openLog?.Close(changedAtUtc);
        context.MachineStateLogs.Add(MachineStateLog.Start(machineId, newState, changedAtUtc));

        await UpdateDowntimeAsync(context, machineId, newState, changedAtUtc, cancellationToken);

        // Makine, durum kayıtları ve duruş kaydı tek transaction içinde yazılır.
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// Makine durunca duruş kaydı açılır, tekrar çalışınca (ya da bağlantı kopunca) kapanır.
    /// Duruş türleri arasındaki geçişler (örn. Beklemede → Arıza) aynı duruş kaydında kalır.
    /// </summary>
    private static async Task UpdateDowntimeAsync(
        HmiDbContext context,
        int machineId,
        MachineState newState,
        DateTime changedAtUtc,
        CancellationToken cancellationToken)
    {
        DowntimeEvent? openDowntime = await context.DowntimeEvents
            .Where(downtime => downtime.MachineId == machineId && downtime.EndedAt == null)
            .OrderByDescending(downtime => downtime.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (newState.IsStopped())
        {
            if (openDowntime is null)
            {
                context.DowntimeEvents.Add(DowntimeEvent.Start(machineId, changedAtUtc));
            }

            return;
        }

        openDowntime?.End(changedAtUtc);
    }
}
