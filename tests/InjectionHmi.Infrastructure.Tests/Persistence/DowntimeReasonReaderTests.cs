using InjectionHmi.Core.Downtime;
using InjectionHmi.Infrastructure.Persistence.Readers;
using InjectionHmi.Infrastructure.Tests.Support;

namespace InjectionHmi.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class DowntimeReasonReaderTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task GetReasonsAsync_ReturnsSeededReasonsInOrder()
    {
        var reader = new DowntimeReasonReader(fixture.ContextFactory);

        IReadOnlyList<DowntimeReasonSummary> reasons = await reader.GetReasonsAsync(CancellationToken.None);

        Assert.Equal(SeedIds.DowntimeReasonCount, reasons.Count);
        Assert.Equal(SeedIds.BreakReason, reasons[0].Id);
        Assert.True(reasons[0].IsPlanned);
        Assert.False(reasons.Single(reason => reason.Id == SeedIds.MachineBreakdownReason).IsPlanned);
    }
}
