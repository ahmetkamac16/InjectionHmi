using InjectionHmi.Core.Production;

namespace InjectionHmi.Core.Tests.Production;

public sealed class ProductionCycleTests
{
    private static readonly DateTime _cycleEnd = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CreateGood_HasNoScrapReason()
    {
        ProductionCycle cycle = ProductionCycle.CreateGood(1, _cycleEnd, 28.4);

        Assert.False(cycle.IsScrap);
        Assert.Equal(ScrapReason.None, cycle.ScrapReason);
    }

    [Fact]
    public void CreateScrap_KeepsReason()
    {
        ProductionCycle cycle = ProductionCycle.CreateScrap(1, _cycleEnd, 28.4, ScrapReason.ShortShot);

        Assert.True(cycle.IsScrap);
        Assert.Equal(ScrapReason.ShortShot, cycle.ScrapReason);
    }

    [Fact]
    public void CreateScrap_WithoutReason_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ProductionCycle.CreateScrap(1, _cycleEnd, 28.4, ScrapReason.None));
    }

    [Fact]
    public void CreateGood_NonPositiveCycleTime_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProductionCycle.CreateGood(1, _cycleEnd, 0));
    }
}
