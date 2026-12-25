namespace InjectionHmi.Core.Tags;

/// <summary>
/// Veri sözlüğündeki bir değişken. Hedef ve sınırlar veritabanından gelir;
/// kodda sabit sınır değeri tutulmaz.
/// </summary>
public sealed class Tag
{
    // EF Core için
    private Tag()
    {
    }

    public int Id { get; private set; }

    /// <summary>Makineye ait değilse (örn. merkezi kurutucu) null.</summary>
    public int? MachineId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>OPC UA düğüm kimliği, örn. "ns=2;s=L1.IMM01.Cushion".</summary>
    public string NodeId { get; private set; } = string.Empty;

    public TagDataType DataType { get; private set; }

    public string Unit { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public double? TargetValue { get; private set; }

    public double? LowLimit { get; private set; }

    public double? HighLimit { get; private set; }

    /// <summary>Geçmişe yazmak için gereken en küçük değişim miktarı.</summary>
    public double Deadband { get; private set; }

    /// <summary>
    /// Hedef tanımlı değilse veya veritabanındaki sınırlar tutarsızsa null döner.
    /// </summary>
    public LimitRange? Limits =>
        TargetValue is not null && LimitRange.IsValid(LowLimit, TargetValue.Value, HighLimit)
            ? new LimitRange(LowLimit, TargetValue.Value, HighLimit)
            : null;

    /// <summary>Hedef tanımlı ama sınırlar tutarsız (örn. alt sınır hedeften büyük).</summary>
    public bool HasInvalidLimits => TargetValue is not null && Limits is null;

    public static Tag Create(
        string name,
        string nodeId,
        TagDataType dataType,
        string unit,
        string description,
        int? machineId = null,
        double deadband = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentOutOfRangeException.ThrowIfNegative(deadband);

        if (!Enum.IsDefined(dataType))
        {
            throw new ArgumentOutOfRangeException(nameof(dataType));
        }

        return new Tag
        {
            Name = name,
            NodeId = nodeId,
            DataType = dataType,
            Unit = unit,
            Description = description,
            MachineId = machineId,
            Deadband = deadband,
        };
    }

    public void SetLimits(LimitRange limits)
    {
        ArgumentNullException.ThrowIfNull(limits);

        TargetValue = limits.Target;
        LowLimit = limits.LowLimit;
        HighLimit = limits.HighLimit;
    }

    public void ClearLimits()
    {
        TargetValue = null;
        LowLimit = null;
        HighLimit = null;
    }

    /// <summary>
    /// Yeni değerin geçmişe yazılması gerekip gerekmediğine karar verir:
    /// ilk değer, kalite değişimi veya deadband'i aşan değişim yazılır.
    /// </summary>
    public bool ShouldRecordHistory(TagValue? previous, TagValue current)
    {
        if (previous is null)
        {
            return true;
        }

        if (previous.Value.Quality != current.Quality)
        {
            return true;
        }

        return Math.Abs(current.Value - previous.Value.Value) > Deadband;
    }
}
