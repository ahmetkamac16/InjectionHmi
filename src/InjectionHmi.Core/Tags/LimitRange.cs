namespace InjectionHmi.Core.Tags;

/// <summary>
/// Bir değerin hedefi ve izin verilen aralığı. ISA-101'deki "sayı yerine bağlam" ilkesinin
/// kaynağıdır: değer her zaman bu aralıkla birlikte gösterilir.
/// Alt veya üst sınır tek taraflı olabilir (örn. çiğ noktası için yalnızca üst sınır).
/// </summary>
public sealed record LimitRange
{
    public LimitRange(double? lowLimit, double target, double? highLimit)
    {
        if (!IsValid(lowLimit, target, highLimit))
        {
            throw new ArgumentException("Limits must satisfy lowLimit <= target <= highLimit.");
        }

        LowLimit = lowLimit;
        Target = target;
        HighLimit = highLimit;
    }

    public double? LowLimit { get; }

    public double Target { get; }

    public double? HighLimit { get; }

    public static bool IsValid(double? lowLimit, double target, double? highLimit)
    {
        if (double.IsNaN(target))
        {
            return false;
        }

        bool lowIsValid = lowLimit is null || lowLimit.Value <= target;
        bool highIsValid = highLimit is null || target <= highLimit.Value;

        return lowIsValid && highIsValid;
    }

    public LimitStatus Evaluate(double value)
    {
        if (LowLimit is not null && value < LowLimit.Value)
        {
            return LimitStatus.BelowLow;
        }

        if (HighLimit is not null && value > HighLimit.Value)
        {
            return LimitStatus.AboveHigh;
        }

        return LimitStatus.WithinLimits;
    }

    public double DeviationFromTarget(double value) => value - Target;
}
