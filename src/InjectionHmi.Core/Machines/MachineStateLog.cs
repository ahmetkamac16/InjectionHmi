namespace InjectionHmi.Core.Machines;

/// <summary>
/// Bir makinenin belirli bir durumda kaldığı süre. Kullanılabilirlik (OEE) ve
/// duruş analizinin kaynağıdır. Açık kayıt (EndedAt = null) makinenin şu anki durumudur.
/// </summary>
public sealed class MachineStateLog
{
    // EF Core için
    private MachineStateLog()
    {
    }

    public long Id { get; private set; }

    public int MachineId { get; private set; }

    public MachineState State { get; private set; }

    public DateTime StartedAt { get; private set; }

    public DateTime? EndedAt { get; private set; }

    public bool IsOpen => EndedAt is null;

    public static MachineStateLog Start(int machineId, MachineState state, DateTime startedAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(machineId);

        if (!Enum.IsDefined(state))
        {
            throw new ArgumentOutOfRangeException(nameof(state));
        }

        return new MachineStateLog
        {
            MachineId = machineId,
            State = state,
            StartedAt = startedAtUtc,
        };
    }

    public void Close(DateTime endedAtUtc)
    {
        if (!IsOpen)
        {
            throw new InvalidOperationException("The state log is already closed.");
        }

        if (endedAtUtc < StartedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(endedAtUtc),
                "End time cannot be earlier than start time.");
        }

        EndedAt = endedAtUtc;
    }

    /// <summary>Kayıt açıksa süre verilen ana kadar hesaplanır.</summary>
    public TimeSpan GetDuration(DateTime nowUtc) => (EndedAt ?? nowUtc) - StartedAt;
}
