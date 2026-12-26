using InjectionHmi.Core.Production;

namespace InjectionHmi.Core.Tests.Production;

public sealed class ManualScrapEntryTests
{
    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ValidEntry_KeepsValues()
    {
        ManualScrapEntry entry = ManualScrapEntry.Create(1, workOrderId: 3, ScrapReason.Flash, 4, "Operator01", _now);

        Assert.Equal(3, entry.WorkOrderId);
        Assert.Equal(ScrapReason.Flash, entry.Reason);
        Assert.Equal(4, entry.Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ManualScrapEntry.MaxQuantity + 1)]
    public void Create_QuantityOutOfRange_Throws(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ManualScrapEntry.Create(1, null, ScrapReason.Flash, quantity, "Operator01", _now));
    }

    [Fact]
    public void Create_WithoutReason_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ManualScrapEntry.Create(1, null, ScrapReason.None, 1, "Operator01", _now));
    }
}
