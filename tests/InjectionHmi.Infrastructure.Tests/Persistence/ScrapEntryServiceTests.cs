using InjectionHmi.Core.Common;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.WorkOrders;
using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Persistence.Writers;
using InjectionHmi.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class ScrapEntryServiceTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task RecordAsync_WithActiveOrder_ReclassifiesGoodParts()
    {
        int orderId = await AddActiveOrderWithGoodPartsAsync(goodParts: 5);

        Result result = await CreateService().RecordAsync(SeedIds.Imm01, ScrapReason.Flash, 2, "Operator01", CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        ManualScrapEntry entry = await context.ManualScrapEntries.SingleAsync();
        WorkOrder order = await context.WorkOrders.SingleAsync(candidate => candidate.Id == orderId);

        Assert.True(result.IsSuccess);
        Assert.Equal(orderId, entry.WorkOrderId);
        Assert.Equal(_now, entry.RecordedAt);
        Assert.Equal(3, order.GoodQuantity);
        Assert.Equal(2, order.ScrapQuantity);
    }

    [Fact]
    public async Task RecordAsync_MoreThanGoodParts_FailsAndSavesNothing()
    {
        await AddActiveOrderWithGoodPartsAsync(goodParts: 1);

        Result result = await CreateService().RecordAsync(SeedIds.Imm01, ScrapReason.Flash, 3, "Operator01", CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();

        Assert.Equal(ScrapErrors.ExceedsGoodQuantity, result.Error);
        Assert.False(await context.ManualScrapEntries.AnyAsync());
    }

    [Fact]
    public async Task RecordAsync_WithoutActiveOrder_SavesEntryWithoutOrder()
    {
        Result result = await CreateService().RecordAsync(SeedIds.Imm01, ScrapReason.Other, 1, "Operator01", CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        ManualScrapEntry entry = await context.ManualScrapEntries.SingleAsync();

        Assert.True(result.IsSuccess);
        Assert.Null(entry.WorkOrderId);
    }

    [Fact]
    public async Task RecordAsync_InvalidQuantity_Fails()
    {
        Result result = await CreateService().RecordAsync(SeedIds.Imm01, ScrapReason.Flash, 0, "Operator01", CancellationToken.None);

        Assert.Equal(ScrapErrors.InvalidQuantity, result.Error);
    }

    private ScrapEntryService CreateService() => new(fixture.ContextFactory, new FixedClock(_now));

    private async Task<int> AddActiveOrderWithGoodPartsAsync(int goodParts)
    {
        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();

        WorkOrder order = WorkOrder.Create("IE-T0001", SeedIds.Imm01, SeedIds.Product1001, plannedQuantity: 100, _now);
        order.Start(_now);

        for (int index = 0; index < goodParts; index++)
        {
            order.RecordCycle(isScrap: false);
        }

        context.WorkOrders.Add(order);
        await context.SaveChangesAsync();
        return order.Id;
    }
}
