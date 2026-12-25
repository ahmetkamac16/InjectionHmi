namespace InjectionHmi.Core.Kpi;

/// <summary>
/// OEE sonucu. Oranlar 0–1 aralığındadır.
/// </summary>
public sealed record OeeResult(
    TimeSpan PlannedTime,
    TimeSpan RunTime,
    int TotalCount,
    int ScrapCount,
    double Availability,
    double Performance,
    double Quality)
{
    public static OeeResult Empty { get; } = new(TimeSpan.Zero, TimeSpan.Zero, 0, 0, 0, 0, 0);

    public int GoodCount => TotalCount - ScrapCount;

    public double Oee => Availability * Performance * Quality;
}
