namespace InjectionHmi.Core.Machines;

/// <summary>
/// Hattaki bir enjeksiyon makinesi.
/// </summary>
public sealed class Machine
{
    // EF Core için
    private Machine()
    {
    }

    public int Id { get; private set; }

    /// <summary>Makine kodu, örn. "IMM01".</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    /// <summary>Hat kodu, örn. "L1".</summary>
    public string LineCode { get; private set; } = string.Empty;

    /// <summary>OEE performans hesabındaki ideal çevrim süresi.</summary>
    public double IdealCycleTimeSeconds { get; private set; }

    public MachineState State { get; private set; }

    public DateTime StateChangedAt { get; private set; }

    public static Machine Create(
        string code,
        string name,
        string lineCode,
        double idealCycleTimeSeconds,
        DateTime createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(lineCode);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(idealCycleTimeSeconds);

        return new Machine
        {
            Code = code,
            Name = name,
            LineCode = lineCode,
            IdealCycleTimeSeconds = idealCycleTimeSeconds,
            State = MachineState.Unknown,
            StateChangedAt = createdAtUtc,
        };
    }

    /// <summary>
    /// Makinenin durumunu değiştirir.
    /// </summary>
    /// <returns>Durum gerçekten değiştiyse true; aynı duruma geçişte false.</returns>
    public bool ChangeState(MachineState newState, DateTime changedAtUtc)
    {
        if (!Enum.IsDefined(newState))
        {
            throw new ArgumentOutOfRangeException(nameof(newState));
        }

        if (changedAtUtc < StateChangedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(changedAtUtc),
                "State change time cannot be earlier than the previous state change.");
        }

        if (newState == State)
        {
            return false;
        }

        State = newState;
        StateChangedAt = changedAtUtc;
        return true;
    }
}
