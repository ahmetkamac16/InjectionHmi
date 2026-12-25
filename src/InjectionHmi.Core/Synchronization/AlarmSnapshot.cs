using InjectionHmi.Core.Alarms;

namespace InjectionHmi.Core.Synchronization;

/// <summary>
/// Alarm listesinde gösterilen bir alarm: olayın durumu ve tanımdaki metinler.
/// MachineId, alarm hat seviyesindeyse (örn. kurutucu) null'dır.
/// </summary>
public sealed record AlarmSnapshot(
    long EventId,
    int DefinitionId,
    string Code,
    int TagId,
    int? MachineId,
    AlarmPriority Priority,
    AlarmState State,
    DateTime RaisedAt,
    double ValueAtRaise,
    string Message,
    string OperatorAction)
{
    public bool IsActive => State is AlarmState.ActiveUnacknowledged or AlarmState.ActiveAcknowledged;

    public bool IsUnacknowledged => State is AlarmState.ActiveUnacknowledged or AlarmState.ClearedUnacknowledged;
}
