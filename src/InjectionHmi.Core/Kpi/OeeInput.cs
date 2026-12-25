namespace InjectionHmi.Core.Kpi;

/// <summary>
/// Bir makinenin belirli bir zaman aralığındaki OEE girdileri.
/// </summary>
/// <param name="PlannedTime">Üretim için planlanan süre (şimdilik vardiyanın geçen kısmı).</param>
/// <param name="RunTime">Makinenin "Çalışıyor" durumunda geçirdiği süre.</param>
/// <param name="IdealCycleTimeSeconds">Tek parçanın ideal çevrim süresi.</param>
public sealed record OeeInput(
    TimeSpan PlannedTime,
    TimeSpan RunTime,
    double IdealCycleTimeSeconds,
    int TotalCount,
    int ScrapCount);
