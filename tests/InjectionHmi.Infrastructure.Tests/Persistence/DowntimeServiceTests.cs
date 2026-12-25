using InjectionHmi.Core.Common;
using InjectionHmi.Core.Downtime;
using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Persistence.Writers;
using InjectionHmi.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class DowntimeServiceTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task AssignReasonAsync_SavesReasonAndOperator()
    {
        long downtimeId = await AddDowntimeAsync();
        var service = new DowntimeService(fixture.ContextFactory, new FixedClock(_now.AddMinutes(5)));

        Result result = await service.AssignReasonAsync(
            downtimeId,
            SeedIds.MachineBreakdownReason,
            "Operator01",
            CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        DowntimeEvent downtime = await context.DowntimeEvents.SingleAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(SeedIds.MachineBreakdownReason, downtime.ReasonId);
        Assert.Equal("Operator01", downtime.ReasonAssignedBy);
        Assert.Equal(_now.AddMinutes(5), downtime.ReasonAssignedAt);
    }

    [Fact]
    public async Task AssignReasonAsync_UnknownReason_Fails()
    {
        long downtimeId = await AddDowntimeAsync();
        var service = new DowntimeService(fixture.ContextFactory, new FixedClock(_now));

        Result result = await service.AssignReasonAsync(downtimeId, reasonId: 999, "Operator01", CancellationToken.None);

        Assert.Equal(DowntimeErrors.ReasonNotFound, result.Error);
    }

    private async Task<long> AddDowntimeAsync()
    {
        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        DowntimeEvent downtime = DowntimeEvent.Start(SeedIds.Imm01, _now);
        context.DowntimeEvents.Add(downtime);
        await context.SaveChangesAsync();
        return downtime.Id;
    }
}
