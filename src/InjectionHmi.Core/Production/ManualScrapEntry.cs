namespace InjectionHmi.Core.Production;

/// <summary>
/// Operatörün elle girdiği hurda. Makine bu parçaları iyi saymıştır (görsel kusur, çapak vb.
/// makinenin algılayamadığı hatalar); giriş, o kadar iyi parçayı hurdaya çevirir.
/// </summary>
public sealed class ManualScrapEntry
{
    /// <summary>Tek girişte kaydedilebilecek en fazla adet (yanlış girişe karşı).</summary>
    public const int MaxQuantity = 50;

    // EF Core için
    private ManualScrapEntry()
    {
    }

    public long Id { get; private set; }

    public int MachineId { get; private set; }

    /// <summary>Girişin yapıldığı anda makinede aktif olan iş emri; yoksa null.</summary>
    public int? WorkOrderId { get; private set; }

    public ScrapReason Reason { get; private set; }

    public int Quantity { get; private set; }

    public DateTime RecordedAt { get; private set; }

    public string RecordedBy { get; private set; } = string.Empty;

    public static bool IsValidQuantity(int quantity) => quantity is >= 1 and <= MaxQuantity;

    public static ManualScrapEntry Create(
        int machineId,
        int? workOrderId,
        ScrapReason reason,
        int quantity,
        string recordedBy,
        DateTime recordedAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(machineId);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedBy);

        if (reason == ScrapReason.None || !Enum.IsDefined(reason))
        {
            throw new ArgumentOutOfRangeException(nameof(reason), "A manual scrap entry needs a reason.");
        }

        if (!IsValidQuantity(quantity))
        {
            throw new ArgumentOutOfRangeException(nameof(quantity));
        }

        return new ManualScrapEntry
        {
            MachineId = machineId,
            WorkOrderId = workOrderId,
            Reason = reason,
            Quantity = quantity,
            RecordedBy = recordedBy,
            RecordedAt = recordedAtUtc,
        };
    }
}
