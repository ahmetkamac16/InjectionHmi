namespace InjectionHmi.Core.Production;

/// <summary>
/// Tamamlanan tek bir enjeksiyon çevrimi. OEE performans ve kalite hesaplarının kaynağıdır.
/// </summary>
public sealed class ProductionCycle
{
    // EF Core için
    private ProductionCycle()
    {
    }

    public long Id { get; private set; }

    public int MachineId { get; private set; }

    public DateTime CycleEnd { get; private set; }

    public double CycleTimeSeconds { get; private set; }

    public bool IsScrap { get; private set; }

    public ScrapReason ScrapReason { get; private set; }

    /// <summary>Çevrimin üretildiği iş emri; aktif iş emri yokken üretilen çevrimlerde null.</summary>
    public int? WorkOrderId { get; private set; }

    public static ProductionCycle CreateGood(int machineId, DateTime cycleEndUtc, double cycleTimeSeconds)
    {
        Validate(machineId, cycleTimeSeconds);

        return new ProductionCycle
        {
            MachineId = machineId,
            CycleEnd = cycleEndUtc,
            CycleTimeSeconds = cycleTimeSeconds,
            IsScrap = false,
            ScrapReason = ScrapReason.None,
        };
    }

    public static ProductionCycle CreateScrap(
        int machineId,
        DateTime cycleEndUtc,
        double cycleTimeSeconds,
        ScrapReason scrapReason)
    {
        Validate(machineId, cycleTimeSeconds);

        if (scrapReason == ScrapReason.None || !Enum.IsDefined(scrapReason))
        {
            throw new ArgumentOutOfRangeException(nameof(scrapReason), "A scrap cycle requires a valid reason.");
        }

        return new ProductionCycle
        {
            MachineId = machineId,
            CycleEnd = cycleEndUtc,
            CycleTimeSeconds = cycleTimeSeconds,
            IsScrap = true,
            ScrapReason = scrapReason,
        };
    }

    public void AssignToWorkOrder(int workOrderId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workOrderId);

        if (WorkOrderId is not null)
        {
            throw new InvalidOperationException("The cycle is already assigned to a work order.");
        }

        WorkOrderId = workOrderId;
    }

    private static void Validate(int machineId, double cycleTimeSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(machineId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cycleTimeSeconds);
    }
}
