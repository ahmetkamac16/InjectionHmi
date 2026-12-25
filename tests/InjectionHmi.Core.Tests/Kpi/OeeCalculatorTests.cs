using InjectionHmi.Core.Kpi;

namespace InjectionHmi.Core.Tests.Kpi;

public sealed class OeeCalculatorTests
{
    private const int Precision = 6;

    [Fact]
    public void Calculate_TypicalShift_MultipliesThreeFactors()
    {
        // 8 saat planlı, 7 saat çalışma, 28 sn ideal çevrim, 800 parça, 16 hurda
        var input = new OeeInput(TimeSpan.FromHours(8), TimeSpan.FromHours(7), 28, 800, 16);

        OeeResult result = OeeCalculator.Calculate(input);

        Assert.Equal(7.0 / 8, result.Availability, Precision);
        Assert.Equal(28.0 * 800 / (7 * 3600), result.Performance, Precision);
        Assert.Equal(784.0 / 800, result.Quality, Precision);
        Assert.Equal(result.Availability * result.Performance * result.Quality, result.Oee, Precision);
        Assert.Equal(784, result.GoodCount);
    }

    [Fact]
    public void Calculate_IdealCycleLongerThanReality_CapsPerformanceAtOne()
    {
        var input = new OeeInput(TimeSpan.FromHours(1), TimeSpan.FromHours(1), 60, 100, 0);

        Assert.Equal(1.0, OeeCalculator.Calculate(input).Performance);
    }

    [Fact]
    public void Calculate_NoProduction_GivesZeroOee()
    {
        var input = new OeeInput(TimeSpan.FromHours(1), TimeSpan.Zero, 28, 0, 0);

        OeeResult result = OeeCalculator.Calculate(input);

        Assert.Equal(0.0, result.Availability);
        Assert.Equal(0.0, result.Performance);
        Assert.Equal(1.0, result.Quality);
        Assert.Equal(0.0, result.Oee);
    }

    [Fact]
    public void Calculate_ScrapGreaterThanTotal_Throws()
    {
        var input = new OeeInput(TimeSpan.FromHours(1), TimeSpan.FromHours(1), 28, 10, 11);

        Assert.Throws<ArgumentOutOfRangeException>(() => OeeCalculator.Calculate(input));
    }

    [Fact]
    public void Combine_SumsInputsInsteadOfAveragingRatios()
    {
        var running = new OeeInput(TimeSpan.FromHours(1), TimeSpan.FromHours(1), 30, 120, 0);
        var stopped = new OeeInput(TimeSpan.FromHours(1), TimeSpan.Zero, 30, 0, 0);

        OeeResult line = OeeCalculator.Combine([running, stopped]);

        // Toplam: 2 saat planlı, 1 saat çalışma → %50 kullanılabilirlik; 120 × 30 sn = 1 saat → %100 performans
        Assert.Equal(0.5, line.Availability, Precision);
        Assert.Equal(1.0, line.Performance, Precision);
        Assert.Equal(0.5, line.Oee, Precision);
    }
}
