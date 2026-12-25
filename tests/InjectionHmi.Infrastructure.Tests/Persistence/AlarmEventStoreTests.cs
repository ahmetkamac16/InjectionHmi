using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Persistence.Writers;
using InjectionHmi.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class AlarmEventStoreTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task RaiseAsync_WhenAlarmAlreadyActive_ReturnsExistingAlarm()
    {
        var store = new AlarmEventStore(fixture.ContextFactory);

        long firstId = await store.RaiseAsync(SeedIds.Imm01CushionLowAlarm, 2.4, _now, CancellationToken.None);
        long secondId = await store.RaiseAsync(SeedIds.Imm01CushionLowAlarm, 2.1, _now.AddSeconds(1), CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        Assert.Equal(firstId, secondId);
        Assert.Equal(1, await context.AlarmEvents.CountAsync());
    }

    [Fact]
    public async Task RaiseAsync_AfterAlarmCleared_CreatesNewAlarm()
    {
        var store = new AlarmEventStore(fixture.ContextFactory);

        long firstId = await store.RaiseAsync(SeedIds.Imm01CushionLowAlarm, 2.4, _now, CancellationToken.None);
        await store.ClearAsync(firstId, _now.AddSeconds(10), CancellationToken.None);
        long secondId = await store.RaiseAsync(SeedIds.Imm01CushionLowAlarm, 2.1, _now.AddSeconds(20), CancellationToken.None);

        Assert.NotEqual(firstId, secondId);
    }
}
