using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Persistence.Writers;
using InjectionHmi.Infrastructure.Synchronization;
using InjectionHmi.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace InjectionHmi.Infrastructure.Tests.Synchronization;

[Collection(DatabaseCollection.Name)]
public sealed class DatabaseSynchronizerTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task SynchronizeOnce_FirstRun_LoadsMasterData()
    {
        var store = new HmiStateStore();
        DatabaseSynchronizer synchronizer = CreateSynchronizer(store);

        await synchronizer.SynchronizeOnceAsync(CancellationToken.None);

        Assert.Equal(ConnectionStatus.Connected, store.Current.Connection);
        Assert.Equal(_now, store.Current.LastSynchronizedAt);
        Assert.Equal(SeedIds.MachineCount, store.Current.Machines.Count);
        Assert.Equal(SeedIds.TagCount, store.Current.Tags.Count);
    }

    [Fact]
    public async Task SynchronizeOnce_AfterValueWritten_ShowsNewValue()
    {
        var store = new HmiStateStore();
        DatabaseSynchronizer synchronizer = CreateSynchronizer(store);
        await synchronizer.SynchronizeOnceAsync(CancellationToken.None);

        using var writer = new TagValueWriter(fixture.ContextFactory);
        await writer.WriteAsync(
            [new TagSample(SeedIds.Imm01CycleTime, new TagValue(28.4, _now, DataQuality.Good))],
            CancellationToken.None);

        await synchronizer.SynchronizeOnceAsync(CancellationToken.None);

        TagSnapshot cycleTime = store.Current.Tags.Single(tag => tag.Id == SeedIds.Imm01CycleTime);
        Assert.Equal(28.4, cycleTime.Value?.Value);
    }

    [Fact]
    public async Task SynchronizeOnce_LimitChangedDirectlyInDatabase_IsPickedUp()
    {
        var store = new HmiStateStore();
        DatabaseSynchronizer synchronizer = CreateSynchronizer(store);
        await synchronizer.SynchronizeOnceAsync(CancellationToken.None);

        try
        {
            // SSMS'ten yapılan bir değişikliği taklit eder.
            await SetMoldTemperatureHighLimitAsync(66.0);

            await synchronizer.SynchronizeOnceAsync(CancellationToken.None);

            TagSnapshot moldTemperature = store.Current.Tags.Single(tag => tag.Id == SeedIds.Imm01MoldTemperature);
            Assert.Equal(66.0, moldTemperature.Limits?.HighLimit);
        }
        finally
        {
            await SetMoldTemperatureHighLimitAsync(65.0);
        }
    }

    [Fact]
    public async Task SynchronizeOnce_RaisedAlarm_AppearsInAlarmList()
    {
        var store = new HmiStateStore();
        DatabaseSynchronizer synchronizer = CreateSynchronizer(store);
        await synchronizer.SynchronizeOnceAsync(CancellationToken.None);

        var alarmStore = new AlarmEventStore(fixture.ContextFactory);
        await alarmStore.RaiseAsync(SeedIds.Imm01CushionLowAlarm, valueAtRaise: 2.4, _now, CancellationToken.None);

        await synchronizer.SynchronizeOnceAsync(CancellationToken.None);

        AlarmSnapshot alarm = Assert.Single(store.Current.Alarms);
        Assert.Equal(AlarmState.ActiveUnacknowledged, alarm.State);
        Assert.Equal(1, store.Current.ActiveAlarmCount);
    }

    private DatabaseSynchronizer CreateSynchronizer(HmiStateStore store) =>
        new(
            fixture.ContextFactory,
            store,
            new FixedClock(_now),
            new SynchronizationOptions(),
            NullLogger<DatabaseSynchronizer>.Instance);

    private async Task SetMoldTemperatureHighLimitAsync(double highLimit)
    {
        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        await context.Database.ExecuteSqlAsync(
            $"UPDATE [Tags] SET [HighLimit] = {highLimit} WHERE [Id] = {SeedIds.Imm01MoldTemperature}");
    }
}
