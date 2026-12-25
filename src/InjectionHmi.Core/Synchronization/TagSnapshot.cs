using InjectionHmi.Core.Tags;

namespace InjectionHmi.Core.Synchronization;

/// <summary>
/// Bir tag'in tanımı ve anlık değeri. Value, tag için henüz değer yazılmadıysa null'dır.
/// </summary>
public sealed record TagSnapshot(
    int Id,
    int? MachineId,
    string Name,
    string Unit,
    string Description,
    TagDataType DataType,
    LimitRange? Limits,
    TagValue? Value)
{
    /// <summary>
    /// Değerin sınırlara göre durumu. Değer veya sınır yoksa, ya da değer güvenilir
    /// değilse (kalite Good değil) null döner; güvenilmeyen değerle karar verilmez.
    /// </summary>
    public LimitStatus? GetLimitStatus()
    {
        if (Limits is null || Value is not { IsGood: true } value)
        {
            return null;
        }

        return Limits.Evaluate(value.Value);
    }
}
