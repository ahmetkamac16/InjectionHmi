using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Alarms;

/// <summary>
/// Oluşmuş bir alarm. Durum geçişleri ISA-18.2 durum makinesini izler:
/// ActiveUnacknowledged → (onay) ActiveAcknowledged → (temizlenme) Closed
/// ActiveUnacknowledged → (temizlenme) ClearedUnacknowledged → (onay) Closed
/// </summary>
public sealed class AlarmEvent
{
    // EF Core için
    private AlarmEvent()
    {
    }

    public long Id { get; private set; }

    public int AlarmDefinitionId { get; private set; }

    public AlarmState State { get; private set; }

    public DateTime RaisedAt { get; private set; }

    public double ValueAtRaise { get; private set; }

    public DateTime? AcknowledgedAt { get; private set; }

    public string? AcknowledgedBy { get; private set; }

    public DateTime? ClearedAt { get; private set; }

    public bool IsActive => State is AlarmState.ActiveUnacknowledged or AlarmState.ActiveAcknowledged;

    public bool IsAcknowledged => AcknowledgedAt is not null;

    /// <summary>Alarm listesinde gösterilir mi? Onaysız temizlenen alarmlar da listede kalır.</summary>
    public bool IsShownInAlarmList => State != AlarmState.Closed;

    public static AlarmEvent Raise(int alarmDefinitionId, double valueAtRaise, DateTime raisedAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(alarmDefinitionId);

        return new AlarmEvent
        {
            AlarmDefinitionId = alarmDefinitionId,
            State = AlarmState.ActiveUnacknowledged,
            RaisedAt = raisedAtUtc,
            ValueAtRaise = valueAtRaise,
        };
    }

    public Result Acknowledge(string acknowledgedBy, DateTime acknowledgedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(acknowledgedBy);
        EnsureNotBeforeRaise(acknowledgedAtUtc, nameof(acknowledgedAtUtc));

        switch (State)
        {
            case AlarmState.ActiveUnacknowledged:
                State = AlarmState.ActiveAcknowledged;
                break;
            case AlarmState.ClearedUnacknowledged:
                State = AlarmState.Closed;
                break;
            default:
                return Result.Failure(AlarmErrors.AlreadyAcknowledged);
        }

        AcknowledgedBy = acknowledgedBy;
        AcknowledgedAt = acknowledgedAtUtc;
        return Result.Success();
    }

    public Result Clear(DateTime clearedAtUtc)
    {
        EnsureNotBeforeRaise(clearedAtUtc, nameof(clearedAtUtc));

        switch (State)
        {
            case AlarmState.ActiveUnacknowledged:
                State = AlarmState.ClearedUnacknowledged;
                break;
            case AlarmState.ActiveAcknowledged:
                State = AlarmState.Closed;
                break;
            default:
                return Result.Failure(AlarmErrors.AlreadyCleared);
        }

        ClearedAt = clearedAtUtc;
        return Result.Success();
    }

    private void EnsureNotBeforeRaise(DateTime timestampUtc, string parameterName)
    {
        if (timestampUtc < RaisedAt)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Timestamp cannot be earlier than the raise time.");
        }
    }
}
