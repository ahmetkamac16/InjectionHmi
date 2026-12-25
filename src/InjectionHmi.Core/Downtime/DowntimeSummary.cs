namespace InjectionHmi.Core.Downtime;

/// <summary>
/// Ekranda gösterilen duruş özeti. Sebep girilmediyse ReasonName ve Category null'dır.
/// </summary>
public sealed record DowntimeSummary(
    long Id,
    DateTime StartedAt,
    DateTime? EndedAt,
    string? ReasonName,
    DowntimeCategory? Category)
{
    public bool IsOpen => EndedAt is null;

    public bool HasReason => ReasonName is not null;

    public TimeSpan GetDuration(DateTime nowUtc) => (EndedAt ?? nowUtc) - StartedAt;
}
