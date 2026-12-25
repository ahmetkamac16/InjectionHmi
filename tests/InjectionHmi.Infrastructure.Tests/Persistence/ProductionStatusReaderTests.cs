using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.WorkOrders;
using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Persistence.Readers;
using InjectionHmi.Infrastructure.Tests.Support;

namespace InjectionHmi.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class ProductionStatusReaderTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetMachineStatusAsync_ReturnsOrdersAndLatestDowntimesFirst()
    {
        await using (HmiDbContext context = fixture.ContextFactory.CreateDbContext())
        {
            WorkOrder active = WorkOrder.Create("IE-T0001", SeedIds.Imm01, SeedIds.Product1001, plannedQuantity: 100, _now);
            active.Start(_now);
            WorkOrder next = WorkOrder.Create("IE-T0002", SeedIds.Imm01, SeedIds.Product1002, plannedQuantity: 50, _now);

            DowntimeEvent older = DowntimeEvent.Start(SeedIds.Imm01, _now.AddMinutes(10));
            older.End(_now.AddMinutes(20));
            older.AssignReason(SeedIds.BreakReason, "Operator01", _now.AddMinutes(10));
            DowntimeEvent latest = DowntimeEvent.Start(SeedIds.Imm01, _now.AddMinutes(30));

            context.WorkOrders.AddRange(active, next);
            context.DowntimeEvents.AddRange(older, latest);
            await context.SaveChangesAsync();
        }

        var reader = new ProductionStatusReader(fixture.ContextFactory);

        MachineProductionStatus status = await reader.GetMachineStatusAsync(SeedIds.Imm01, 5, CancellationToken.None);

        Assert.Equal("IE-T0001", status.ActiveOrder?.OrderNumber);
        Assert.Equal("P-1001", status.ActiveOrder?.ProductCode);
        Assert.Equal("IE-T0002", status.NextOrder?.OrderNumber);
        Assert.Equal(2, status.RecentDowntimes.Count);
        Assert.False(status.RecentDowntimes[0].HasReason);
        Assert.Equal(DowntimeCategory.Planned, status.RecentDowntimes[1].Category);
    }
}
