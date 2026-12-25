using InjectionHmi.Core.Tags;

namespace InjectionHmi.Core.Tests.Tags;

public sealed class LimitRangeTests
{
    [Theory]
    [InlineData(55.0, LimitStatus.WithinLimits)]
    [InlineData(60.0, LimitStatus.WithinLimits)]
    [InlineData(65.0, LimitStatus.WithinLimits)]
    [InlineData(54.9, LimitStatus.BelowLow)]
    [InlineData(65.1, LimitStatus.AboveHigh)]
    public void Evaluate_TwoSidedRange_ReturnsExpectedStatus(double value, LimitStatus expected)
    {
        var limits = new LimitRange(lowLimit: 55, target: 60, highLimit: 65);

        Assert.Equal(expected, limits.Evaluate(value));
    }

    [Fact]
    public void Evaluate_HighLimitOnly_NeverReportsBelowLow()
    {
        // Çiğ noktası gibi yalnızca üst sınırı olan değerler
        var limits = new LimitRange(lowLimit: null, target: -40, highLimit: -30);

        Assert.Equal(LimitStatus.WithinLimits, limits.Evaluate(-80));
        Assert.Equal(LimitStatus.AboveHigh, limits.Evaluate(-25));
    }

    [Fact]
    public void DeviationFromTarget_ReturnsSignedDifference()
    {
        var limits = new LimitRange(55, 60, 65);

        Assert.Equal(1.8, limits.DeviationFromTarget(61.8), precision: 6);
        Assert.Equal(-3.0, limits.DeviationFromTarget(57.0), precision: 6);
    }

    [Theory]
    [InlineData(61.0, 60.0, 65.0)]
    [InlineData(55.0, 60.0, 59.0)]
    public void Constructor_InconsistentLimits_Throws(double low, double target, double high)
    {
        Assert.Throws<ArgumentException>(() => new LimitRange(low, target, high));
    }

    [Fact]
    public void IsValid_NaNTarget_ReturnsFalse()
    {
        Assert.False(LimitRange.IsValid(null, double.NaN, null));
    }
}
