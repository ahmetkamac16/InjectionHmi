using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence.Writers;

internal sealed class ProductionRecorder(IDbContextFactory<HmiDbContext> contextFactory) : IProductionRecorder
{
    public async Task RecordCycleAsync(ProductionCycle cycle, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(cycle);

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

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

        // Makine, eski kaydın kapanışı ve yeni kayıt tek transaction içinde yazılır.
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
