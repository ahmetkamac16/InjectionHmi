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

    public int ActiveAlarmCount => Alarms.Count(alarm => alarm.IsActive);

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
