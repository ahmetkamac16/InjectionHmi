using InjectionHmi.Core.Machines;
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

    private static DateTime At(int seconds) =>
        new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);
}
