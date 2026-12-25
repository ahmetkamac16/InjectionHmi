using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.Infrastructure.Alarms;
using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Persistence.Writers;
using InjectionHmi.Infrastructure.Synchronization;
using InjectionHmi.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace InjectionHmi.Infrastructure.Tests.Alarms;

/// <summary>
/// Uçtan uca alarm akışı: değer yazılır → eşzamanlama okur → alarm motoru değerlendirip yazar.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class AlarmMonitorTests(DatabaseFixture fixture) : IAsyncLifetime
{
    // IMM01 yastık alarmı: 3 mm altı, 90 sn gecikme, 0,5 mm histerezis (ana veri).
    private const int CushionLowDelaySeconds = 90;

    private static readonly DateTime _start = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task LowCushion_RaisesAlarmAfterDelay_AndClearsAfterRecovery()
    {
        var clock = new MutableClock(_start);
        var store = new HmiStateStore();
        DatabaseSynchronizer synchronizer = CreateSynchronizer(store, clock);
        AlarmMonitor monitor = CreateMonitor(store, clock);
        using var writer = new TagValueWriter(fixture.ContextFactory);

        // Yastık 2 mm'ye düştü; gecikme dolmadan alarm oluşmaz.
        await WriteCushionAsync(writer, 2.0, clock.UtcNow);
        await synchronizer.SynchronizeOnceAsync(CancellationToken.None);
        await monitor.EvaluateOnceAsync(CancellationToken.None);
        Assert.Empty(await GetAlarmsAsync());

        // Gecikme doldu: alarm oluşur.
        clock.UtcNow = _start.AddSeconds(CushionLowDelaySeconds + 1);
        await synchronizer.SynchronizeOnceAsync(CancellationToken.None);
        await monitor.EvaluateOnceAsync(CancellationToken.None);

        AlarmEvent raised = Assert.Single(await GetAlarmsAsync());
        Assert.Equal(SeedIds.Imm01CushionLowAlarm, raised.AlarmDefinitionId);
        Assert.Equal(AlarmState.ActiveUnacknowledged, raised.State);

        // Yastık 4 mm'ye döndü (eşik + histerezis üzerinde): alarm temizlenir ama onaysız kalır.
        clock.UtcNow = _start.AddSeconds(CushionLowDelaySeconds + 2);
        await WriteCushionAsync(writer, 4.0, clock.UtcNow);
        await synchronizer.SynchronizeOnceAsync(CancellationToken.None);
        await monitor.EvaluateOnceAsync(CancellationToken.None);

        AlarmEvent cleared = Assert.Single(await GetAlarmsAsync());
        Assert.Equal(AlarmState.ClearedUnacknowledged, cleared.State);
    }

    private DatabaseSynchronizer CreateSynchronizer(HmiStateStore store, MutableClock clock) =>
        new(
            fixture.ContextFactory,
            store,
            clock,
            new SynchronizationOptions(),
            NullLogger<DatabaseSynchronizer>.Instance);

    private AlarmMonitor CreateMonitor(HmiStateStore store, MutableClock clock) =>
        new(
            store,
            new AlarmEventStore(fixture.ContextFactory),
            clock,
            new AlarmMonitorOptions(),
            NullLogger<AlarmMonitor>.Instance);

    private static Task WriteCushionAsync(TagValueWriter writer, double value, DateTime timestampUtc) =>
        writer.WriteAsync(
            [new TagSample(SeedIds.Imm01Cushion, new TagValue(value, timestampUtc, DataQuality.Good))],
            CancellationToken.None);

    private async Task<List<AlarmEvent>> GetAlarmsAsync()
    {
        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        return await context.AlarmEvents.ToListAsync();
    }
}
