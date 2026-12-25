using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Tags;

namespace InjectionHmi.Core.Synchronization;

/// <summary>
/// Veritabanından okunan, değiştirilemeyen anlık görüntü. Ekranlar yalnızca bunu gösterir;
/// veritabanına doğrudan gitmez.
/// </summary>
public sealed record HmiSnapshot(
    ConnectionStatus Connection,
    DateTime? LastSynchronizedAt,
    IReadOnlyList<MachineSnapshot> Machines,
    IReadOnlyList<TagSnapshot> Tags,
    IReadOnlyList<AlarmSnapshot> Alarms)
{
    public static HmiSnapshot Empty { get; } = new(ConnectionStatus.Connecting, null, [], [], []);

    /// <summary>Alarm tanımları. Alarm motoru bunları anlık değerlerle değerlendirir.</summary>
    public IReadOnlyList<AlarmDefinition> AlarmDefinitions { get; init; } = [];

    public int ActiveAlarmCount => Alarms.Count(alarm => alarm.IsActive);

    /// <param name="machineId">Hat seviyesindeki tag'ler için null.</param>
    public TagSnapshot? FindTag(int? machineId, string tagName) =>
        Tags.FirstOrDefault(tag => tag.MachineId == machineId && tag.Name == tagName);

    /// <summary>Bir makinenin alarmları, operatörün ilgilenmesi gereken sırayla.</summary>
    public IReadOnlyList<AlarmSnapshot> GetMachineAlarms(int machineId) =>
        Alarms.Where(alarm => alarm.MachineId == machineId).OrderByUrgency();

    public string? FindMachineCode(int? machineId) =>
        machineId is null ? null : Machines.FirstOrDefault(machine => machine.Id == machineId)?.Code;

    /// <summary>
    /// Bağlantı koptuğunda gösterilecek görüntü: son bilinen değerler korunur
    /// ama kaliteleri Bad olarak işaretlenir (ekranda soluk ve "?" ile gösterilir).
    /// </summary>
    public HmiSnapshot AsDisconnected()
    {
        TagSnapshot[] tags = Tags
            .Select(tag => tag.Value is null
                ? tag
                : tag with { Value = tag.Value.Value with { Quality = DataQuality.Bad } })
            .ToArray();

        return this with { Connection = ConnectionStatus.Disconnected, Tags = tags };
    }
}
