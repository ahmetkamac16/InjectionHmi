using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.WorkOrders;
using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Persistence.Writers;
using InjectionHmi.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class ProductionRecorderTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ChangeMachineStateAsync_ClosesPreviousLogAndOpensNewOne()
    {
        var recorder = new ProductionRecorder(fixture.ContextFactory);

        await recorder.ChangeMachineStateAsync(SeedIds.Imm01, MachineState.Running, At(0), CancellationToken.None);
        await recorder.ChangeMachineStateAsync(SeedIds.Imm01, MachineState.Fault, At(60), CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        Machine machine = await context.Machines.SingleAsync(m => m.Id == SeedIds.Imm01);
        List<MachineStateLog> logs = await context.MachineStateLogs
            .Where(log => log.MachineId == SeedIds.Imm01)
            .OrderBy(log => log.StartedAt)
            .ToListAsync();

        Assert.Equal(MachineState.Fault, machine.State);
        Assert.Equal(2, logs.Count);
        Assert.Equal(At(60), logs[0].EndedAt);
        Assert.True(logs[1].IsOpen);
    }

    [Fact]
    public async Task ChangeMachineStateAsync_SameState_DoesNotCreateLog()
    {
        var recorder = new ProductionRecorder(fixture.ContextFactory);

        await recorder.ChangeMachineStateAsync(SeedIds.Imm01, MachineState.Running, At(0), CancellationToken.None);
        bool changed = await recorder.ChangeMachineStateAsync(
            SeedIds.Imm01,
            MachineState.Running,
            At(10),
            CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        Assert.False(changed);
        Assert.Equal(1, await context.MachineStateLogs.CountAsync(log => log.MachineId == SeedIds.Imm01));
    }

    [Fact]
    public async Task ChangeMachineStateAsync_StopAndRestart_OpensAndClosesOneDowntime()
    {
        var recorder = new ProductionRecorder(fixture.ContextFactory);

        await recorder.ChangeMachineStateAsync(SeedIds.Imm01, MachineState.Running, At(0), CancellationToken.None);
        await recorder.ChangeMachineStateAsync(SeedIds.Imm01, MachineState.Idle, At(60), CancellationToken.None);
        await recorder.ChangeMachineStateAsync(SeedIds.Imm01, MachineState.Fault, At(90), CancellationToken.None);
        await recorder.ChangeMachineStateAsync(SeedIds.Imm01, MachineState.Running, At(300), CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        DowntimeEvent downtime = await context.DowntimeEvents.SingleAsync(d => d.MachineId == SeedIds.Imm01);

        // Beklemede → Arıza geçişi aynı duruş kaydında kalır.
        Assert.Equal(At(60), downtime.StartedAt);
        Assert.Equal(At(300), downtime.EndedAt);
    }

    [Fact]
    public async Task RecordCycleAsync_QuantityReached_CompletesOrderAndStartsNext()
    {
        int activeOrderId;
        int nextOrderId;

        await using (HmiDbContext setup = fixture.ContextFactory.CreateDbContext())
        {
            WorkOrder active = WorkOrder.Create("IE-T0001", SeedIds.Imm01, SeedIds.Product1001, plannedQuantity: 1, At(0));
            active.Start(At(0));
            WorkOrder next = WorkOrder.Create("IE-T0002", SeedIds.Imm01, SeedIds.Product1002, plannedQuantity: 5, At(1));
            setup.WorkOrders.AddRange(active, next);
            await setup.SaveChangesAsync();
            activeOrderId = active.Id;
            nextOrderId = next.Id;
        }

        var recorder = new ProductionRecorder(fixture.ContextFactory);
        await recorder.RecordCycleAsync(ProductionCycle.CreateGood(SeedIds.Imm01, At(28), 28), CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        ProductionCycle cycle = await context.ProductionCycles.SingleAsync();
        WorkOrder completed = await context.WorkOrders.SingleAsync(order => order.Id == activeOrderId);
        WorkOrder started = await context.WorkOrders.SingleAsync(order => order.Id == nextOrderId);

        Assert.Equal(activeOrderId, cycle.WorkOrderId);
        Assert.Equal(WorkOrderStatus.Completed, completed.Status);
        Assert.Equal(1, completed.GoodQuantity);
        Assert.Equal(WorkOrderStatus.Active, started.Status);
    }

    private static DateTime At(int seconds) =>
        new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);
}
