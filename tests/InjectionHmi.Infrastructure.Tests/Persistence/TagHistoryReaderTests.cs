using InjectionHmi.Core.Tags;
using InjectionHmi.Infrastructure.Persistence.Readers;
using InjectionHmi.Infrastructure.Persistence.Writers;
using InjectionHmi.Infrastructure.Tests.Support;

namespace InjectionHmi.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class TagHistoryReaderTests(DatabaseFixture fixture) : IAsyncLifetime
{
    // Kalıp sıcaklığı tag'inin deadband'i 0,3 °C; aşağıdaki her değer geçmişe yazılır.
    private const int TagId = SeedIds.Imm01MoldTemperature;

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetHistoryAsync_IncludesLastValueBeforeRangeAndValuesInRange()
    {
        using var writer = new TagValueWriter(fixture.ContextFactory);
        await writer.WriteAsync([Sample(60.0, minutes: 0)], CancellationToken.None);
        await writer.WriteAsync([Sample(61.0, minutes: 10)], CancellationToken.None);
        await writer.WriteAsync([Sample(62.0, minutes: 20)], CancellationToken.None);
        await writer.WriteAsync([Sample(63.0, minutes: 30)], CancellationToken.None);

        var reader = new TagHistoryReader(fixture.ContextFactory);
        IReadOnlyDictionary<int, IReadOnlyList<TagValue>> history = await reader.GetHistoryAsync(
            [TagId],
            At(minutes: 15),
            At(minutes: 40),
            CancellationToken.None);

        Assert.Equal(new[] { 61.0, 62.0, 63.0 }, history[TagId].Select(value => value.Value));
    }

    [Fact]
    public async Task GetHistoryAsync_TagWithoutHistory_ReturnsEmptyList()
    {
        var reader = new TagHistoryReader(fixture.ContextFactory);

        IReadOnlyDictionary<int, IReadOnlyList<TagValue>> history = await reader.GetHistoryAsync(
            [TagId],
            At(minutes: 0),
            At(minutes: 30),
            CancellationToken.None);

        Assert.Empty(history[TagId]);
    }

    private static TagSample Sample(double value, int minutes) =>
        new(TagId, new TagValue(value, At(minutes), DataQuality.Good));

    private static DateTime At(int minutes) =>
        new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddMinutes(minutes);
}
