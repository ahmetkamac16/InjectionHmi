namespace InjectionHmi.Core.WorkOrders;

/// <summary>
/// Ekranda gösterilen iş emri özeti (ürün bilgisiyle birlikte).
/// </summary>
public sealed record WorkOrderSummary(
    int Id,
    string OrderNumber,
    string ProductCode,
    string ProductName,
    string Material,
    double IdealCycleTimeSeconds,
    int PlannedQuantity,
    int GoodQuantity,
    int ScrapQuantity,
    WorkOrderStatus Status,
    DateTime? StartedAt)
{
    public int RemainingQuantity => Math.Max(0, PlannedQuantity - GoodQuantity);

    /// <summary>Tamamlanma oranı (0..1).</summary>
    public double Progress => PlannedQuantity == 0 ? 0 : Math.Clamp((double)GoodQuantity / PlannedQuantity, 0, 1);

    /// <summary>
    /// Kalan iyi parçaların ideal çevrim süresiyle ne zaman biteceği. Hurda ve duruşlar
    /// hesaba katılmaz; kaba bir tahmindir.
    /// </summary>
    public DateTime EstimateFinishUtc(DateTime nowUtc) =>
        nowUtc.AddSeconds(RemainingQuantity * IdealCycleTimeSeconds);
}
