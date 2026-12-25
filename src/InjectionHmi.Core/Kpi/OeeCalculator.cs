namespace InjectionHmi.Core.Kpi;

/// <summary>
/// OEE = Kullanılabilirlik × Performans × Kalite
/// <list type="bullet">
/// <item>Kullanılabilirlik = Çalışma süresi / Planlı süre</item>
/// <item>Performans = (İdeal çevrim süresi × Toplam adet) / Çalışma süresi</item>
/// <item>Kalite = İyi adet / Toplam adet</item>
/// </list>
/// Oranlar 0–1 aralığına sınırlanır (ör. ideal çevrim süresi gerçeğinden uzun tanımlanmışsa
/// performans %100'ü geçmez). Hiç parça üretilmediyse kalite %100 kabul edilir; OEE yine de
/// performans sıfır olduğu için sıfır çıkar.
/// </summary>
public static class OeeCalculator
{
    public static OeeResult Calculate(OeeInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Validate(input);

        return Compute(
            input.PlannedTime,
            input.RunTime,
            input.IdealCycleTimeSeconds * input.TotalCount,
            input.TotalCount,
            input.ScrapCount);
    }

    /// <summary>
    /// Birden fazla makinenin (örn. hattın) toplam OEE'si. Oranların ortalaması alınmaz;
    /// süreler ve adetler toplanıp formül bir kez uygulanır.
    /// </summary>
    public static OeeResult Combine(IEnumerable<OeeInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        OeeInput[] inputArray = inputs.ToArray();

        foreach (OeeInput input in inputArray)
        {
            Validate(input);
        }

        return Compute(
            TimeSpan.FromTicks(inputArray.Sum(input => input.PlannedTime.Ticks)),
            TimeSpan.FromTicks(inputArray.Sum(input => input.RunTime.Ticks)),
            inputArray.Sum(input => input.IdealCycleTimeSeconds * input.TotalCount),
            inputArray.Sum(input => input.TotalCount),
            inputArray.Sum(input => input.ScrapCount));
    }

    private static OeeResult Compute(
        TimeSpan plannedTime,
        TimeSpan runTime,
        double idealProductionSeconds,
        int totalCount,
        int scrapCount)
    {
        double availability = plannedTime > TimeSpan.Zero
            ? Ratio(runTime.TotalSeconds, plannedTime.TotalSeconds)
            : 0;

        double performance = runTime > TimeSpan.Zero
            ? Ratio(idealProductionSeconds, runTime.TotalSeconds)
            : 0;

        double quality = totalCount > 0
            ? Ratio(totalCount - scrapCount, totalCount)
            : 1;

        return new OeeResult(plannedTime, runTime, totalCount, scrapCount, availability, performance, quality);
    }

    private static double Ratio(double numerator, double denominator) => Math.Clamp(numerator / denominator, 0, 1);

    private static void Validate(OeeInput input)
    {
        if (input.PlannedTime < TimeSpan.Zero || input.RunTime < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "Durations cannot be negative.");
        }

        if (input.TotalCount < 0 || input.ScrapCount < 0 || input.ScrapCount > input.TotalCount)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "Counts must satisfy 0 <= scrap <= total.");
        }

        if (input.IdealCycleTimeSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "Ideal cycle time cannot be negative.");
        }
    }
}
