using InjectionHmi.Core.Tags;
using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Persistence.Writers;
using InjectionHmi.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class TagValueWriterTests(DatabaseFixture fixture) : IAsyncLifetime
{
    // Kalıp sıcaklığı tag'inin deadband'i 0,3 °C.
    private const int TagId = SeedIds.Imm01MoldTemperature;

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task WriteAsync_FirstValue_CreatesCurrentValueAndHistory()
    {
        using var writer = new TagValueWriter(fixture.ContextFactory);

        await writer.WriteAsync([Sample(60.0, secondsAfterStart: 0)], CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        TagCurrentValue current = await context.TagCurrentValues.SingleAsync(v => v.TagId == TagId);
        Assert.Equal(60.0, current.Value);
        Assert.Equal(1, await context.TagHistory.CountAsync(h => h.TagId == TagId));
    }

    [Fact]
    public async Task WriteAsync_ChangeWithinDeadband_UpdatesCurrentValueOnly()
    {
        using var writer = new TagValueWriter(fixture.ContextFactory);

        await writer.WriteAsync([Sample(60.0, secondsAfterStart: 0)], CancellationToken.None);
        await writer.WriteAsync([Sample(60.2, secondsAfterStart: 1)], CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        TagCurrentValue current = await context.TagCurrentValues.SingleAsync(v => v.TagId == TagId);
        Assert.Equal(60.2, current.Value);
        Assert.Equal(1, await context.TagHistory.CountAsync(h => h.TagId == TagId));
    }

    [Fact]
    public async Task WriteAsync_SlowDrift_IsRecordedOnceItExceedsDeadbandFromLastRecordedValue()
    {
        using var writer = new TagValueWriter(fixture.ContextFactory);

        // Her adım deadband'den küçük ama toplam kayma deadband'i aşıyor.
        await writer.WriteAsync([Sample(60.0, secondsAfterStart: 0)], CancellationToken.None);
        await writer.WriteAsync([Sample(60.2, secondsAfterStart: 1)], CancellationToken.None);
        await writer.WriteAsync([Sample(60.4, secondsAfterStart: 2)], CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        Assert.Equal(2, await context.TagHistory.CountAsync(h => h.TagId == TagId));
    }

    [Fact]
    public async Task WriteAsync_OlderValue_IsIgnored()
    {
        using var writer = new TagValueWriter(fixture.ContextFactory);

        await writer.WriteAsync([Sample(60.0, secondsAfterStart: 10)], CancellationToken.None);
        await writer.WriteAsync([Sample(70.0, secondsAfterStart: 5)], CancellationToken.None);

        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();
        TagCurrentValue current = await context.TagCurrentValues.SingleAsync(v => v.TagId == TagId);
        Assert.Equal(60.0, current.Value);
        Assert.Equal(1, await context.TagHistory.CountAsync(h => h.TagId == TagId));
    }

    private static TagSample Sample(double value, int secondsAfterStart) =>
        new(
            TagId,
            new TagValue(
                value,
                new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(secondsAfterStart),
                DataQuality.Good));
}
