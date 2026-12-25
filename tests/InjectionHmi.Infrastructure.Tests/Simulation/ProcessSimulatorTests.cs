using InjectionHmi.Core.Machines;
using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Persistence.Writers;
using InjectionHmi.Infrastructure.Simulation;
using InjectionHmi.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace InjectionHmi.Infrastructure.Tests.Simulation;

[Collection(DatabaseCollection.Name)]
public sealed class ProcessSimulatorTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task TickOnce_WritesEveryTagAndStartsAllMachines()
    {
        using var writer = new TagValueWriter(fixture.ContextFactory);
        ProcessSimulator simulator = CreateSimulator(writer);

        await simulator.TickOnceAsync(CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        Assert.Equal(SeedIds.TagCount, await context.TagCurrentValues.CountAsync());
        Assert.All(await context.Machines.ToListAsync(), machine => Assert.Equal(MachineState.Running, machine.State));
        Assert.Equal(SeedIds.MachineCount, await context.MachineStateLogs.CountAsync());
    }

    [Fact]
    public async Task TickOnce_WithHighTimeScale_RecordsCycles()
    {
        using var writer = new TagValueWriter(fixture.ContextFactory);
        ProcessSimulator simulator = CreateSimulator(writer);
        simulator.SetTimeScale(SimulationOptions.MaxTimeScale);

        // 1 sn × 100 = 100 sn simülasyon: makine başına ~3 çevrim
        await simulator.TickOnceAsync(CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        Assert.True(await context.ProductionCycles.CountAsync() >= SeedIds.MachineCount * 2);
    }

    [Fact]
    public async Task RequestMachineState_IsWrittenOnNextTick()
    {
        using var writer = new TagValueWriter(fixture.ContextFactory);
        ProcessSimulator simulator = CreateSimulator(writer);
        await simulator.TickOnceAsync(CancellationToken.None);

        simulator.RequestMachineState(SeedIds.Imm01, MachineState.Setup);
        await simulator.TickOnceAsync(CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        Machine machine = await context.Machines.SingleAsync(m => m.Id == SeedIds.Imm01);
        Assert.Equal(MachineState.Setup, machine.State);
    }

    private ProcessSimulator CreateSimulator(TagValueWriter writer) =>
        new(
            fixture.ContextFactory,
            writer,
            new ProductionRecorder(fixture.ContextFactory),
            new FixedClock(_now),
            new SimulationOptions(),
            NullLogger<ProcessSimulator>.Instance);
}
