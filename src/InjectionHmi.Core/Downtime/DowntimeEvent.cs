namespace InjectionHmi.Core.Downtime;

/// <summary>
/// Makinenin durduğu bir zaman aralığı. Makine çalışmayı bırakınca açılır, tekrar
/// çalışınca kapanır. Sebep sonradan (operatör tarafından) atanabilir.
/// </summary>
public sealed class DowntimeEvent
{
    // EF Core için
    private DowntimeEvent()
    {
    }

    public long Id { get; private set; }

    public int MachineId { get; private set; }

    public DateTime StartedAt { get; private set; }

    public DateTime? EndedAt { get; private set; }

    /// <summary>Atanan sebep; henüz girilmediyse null.</summary>
    public int? ReasonId { get; private set; }

    public string? ReasonAssignedBy { get; private set; }

    public DateTime? ReasonAssignedAt { get; private set; }

    public bool IsOpen => EndedAt is null;

    public static DowntimeEvent Start(int machineId, DateTime startedAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(machineId);

        return new DowntimeEvent
        {
            MachineId = machineId,
            StartedAt = startedAtUtc,
        };
    }

    public void End(DateTime endedAtUtc)
    {
        if (!IsOpen)
        {
            throw new InvalidOperationException("The downtime has already ended.");
        }

        if (endedAtUtc < StartedAt)
        {
            throw new ArgumentOutOfRangeException(nameof(endedAtUtc), "A downtime cannot end before it starts.");
        }

        EndedAt = endedAtUtc;
    }

    /// <summary>Sebebi atar; yanlış girilen sebep tekrar atanarak düzeltilebilir.</summary>
    public void AssignReason(int reasonId, string assignedBy, DateTime assignedAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(reasonId);
        ArgumentException.ThrowIfNullOrWhiteSpace(assignedBy);

        ReasonId = reasonId;
        ReasonAssignedBy = assignedBy;
        ReasonAssignedAt = assignedAtUtc;
    }

    public TimeSpan GetDuration(DateTime nowUtc) => (EndedAt ?? nowUtc) - StartedAt;
}
