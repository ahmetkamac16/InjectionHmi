using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;

namespace InjectionHmi.Infrastructure.Synchronization;

/// <summary>
/// Veritabanı entity'lerini ekranların kullandığı değiştirilemez görüntülere dönüştürür.
/// </summary>
internal static class SnapshotMapper
{
    public static MachineSnapshot ToSnapshot(Machine machine) =>
        new(machine.Id, machine.Code, machine.Name, machine.State, machine.StateChangedAt);

    public static TagSnapshot ToSnapshot(Tag tag, TagCurrentValue? currentValue) =>
        new(
            tag.Id,
            tag.MachineId,
            tag.Name,
            tag.Unit,
            tag.Description,
            tag.DataType,
            tag.Limits,
            currentValue?.ToTagValue());

    public static AlarmSnapshot ToSnapshot(AlarmEvent alarm, AlarmDefinition definition, int? machineId) =>
        new(
            alarm.Id,
            definition.Id,
            definition.Code,
            definition.TagId,
            machineId,
            definition.Priority,
            alarm.State,
            alarm.RaisedAt,
            alarm.ValueAtRaise,
            definition.Message,
            definition.OperatorAction);
}
