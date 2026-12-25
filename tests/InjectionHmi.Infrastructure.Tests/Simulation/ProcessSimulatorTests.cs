using InjectionHmi.Core.Machines;
using InjectionHmi.Core.WorkOrders;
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

    [Fact]
    public async Task FirstTick_WithBackfill_CreatesHistoryOnlyOnce()
    {
        var options = new SimulationOptions { BackfillHours = 1 };
        using var writer = new TagValueWriter(fixture.ContextFactory);

        await CreateSimulator(writer, options).TickOnceAsync(CancellationToken.None);
        int cyclesAfterFirstStart = await CountCyclesAsync();

        // İkinci açılışta son 1 saatte çevrim olduğu için tekrar üretilmez.
        using var secondWriter = new TagValueWriter(fixture.ContextFactory);
        await CreateSimulator(secondWriter, options).TickOnceAsync(CancellationToken.None);
        int cyclesAfterSecondStart = await CountCyclesAsync();

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();

        // 1 saat × 4 makine, ~28 sn çevrim, ara sıra duruşlarla: birkaç yüz çevrim
        Assert.InRange(cyclesAfterFirstStart, 300, 520);
        Assert.True(cyclesAfterSecondStart - cyclesAfterFirstStart < SeedIds.MachineCount * 2);
        Assert.True(await context.TagHistory.AnyAsync());
        Assert.True(await context.MachineStateLogs.CountAsync() >= SeedIds.MachineCount);

        // Her makinede bir aktif iş emri olmalı ve çevrimler iş emirlerine bağlanmış olmalı.
        Assert.Equal(
            SeedIds.MachineCount,
            await context.WorkOrders.CountAsync(order => order.Status == WorkOrderStatus.Active));
        Assert.True(await context.ProductionCycles.AnyAsync(cycle => cycle.WorkOrderId != null));
    }

    private async Task<int> CountCyclesAsync()
    {
        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        return await context.ProductionCycles.CountAsync();
    }

    private ProcessSimulator CreateSimulator(TagValueWriter writer, SimulationOptions? options = null)
    {
        SimulationOptions simulationOptions = options ?? new SimulationOptions();

        return new ProcessSimulator(
            fixture.ContextFactory,
            writer,
            new ProductionRecorder(fixture.ContextFactory),
            new FixedClock(_now),
            simulationOptions,
            new HistoryBackfiller(fixture.ContextFactory, simulationOptions, NullLogger<HistoryBackfiller>.Instance),
            NullLogger<ProcessSimulator>.Instance);
    }
}
