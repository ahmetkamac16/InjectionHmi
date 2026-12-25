using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;

namespace InjectionHmi.Core.Tests.Synchronization;

public sealed class HmiSnapshotTests
{
    [Fact]
    public void AsDisconnected_MarksValuesBadButKeepsLastValue()
    {
        HmiSnapshot snapshot = CreateSnapshot(new TagValue(61.8, At(0), DataQuality.Good));

        HmiSnapshot disconnected = snapshot.AsDisconnected();

        TagValue value = disconnected.Tags.Single().Value!.Value;
        Assert.Equal(ConnectionStatus.Disconnected, disconnected.Connection);
        Assert.Equal(DataQuality.Bad, value.Quality);
        Assert.Equal(61.8, value.Value);
    }

    [Fact]
    public void AsDisconnected_TagWithoutValue_StaysWithoutValue()
    {
        HmiSnapshot snapshot = CreateSnapshot(value: null);

        HmiSnapshot disconnected = snapshot.AsDisconnected();

        Assert.Null(disconnected.Tags.Single().Value);
    }

    [Fact]
    public void ActiveAlarmCount_IgnoresClearedAlarms()
    {
        HmiSnapshot snapshot = HmiSnapshot.Empty with
        {
            Alarms =
            [
                CreateAlarm(1, AlarmState.ActiveUnacknowledged),
                CreateAlarm(2, AlarmState.ActiveAcknowledged),
                CreateAlarm(3, AlarmState.ClearedUnacknowledged),
            ],
        };

        Assert.Equal(2, snapshot.ActiveAlarmCount);
    }

    [Fact]
    public void Publish_UpdatesCurrentAndRaisesEvent()
    {
        var store = new HmiStateStore();
        HmiSnapshot? received = null;
        store.SnapshotChanged += (_, snapshot) => received = snapshot;
        HmiSnapshot published = HmiSnapshot.Empty with { Connection = ConnectionStatus.Connected };

        store.Publish(published);

        Assert.Same(published, store.Current);
        Assert.Same(published, received);
    }

    private static HmiSnapshot CreateSnapshot(TagValue? value)
    {
        var tag = new TagSnapshot(
            Id: 5,
            MachineId: 1,
            Name: "MoldTemperature",
            Unit: "°C",
            Description: "Kalıp sıcaklığı",
            DataType: TagDataType.Double,
            Limits: new LimitRange(55, 60, 65),
            Value: value);

        return HmiSnapshot.Empty with { Connection = ConnectionStatus.Connected, Tags = [tag] };
    }

    private static AlarmSnapshot CreateAlarm(long eventId, AlarmState state) =>
        new(
            eventId,
            DefinitionId: 1,
            Code: "IMM01.CushionLow",
            TagId: 2,
            MachineId: 1,
            AlarmPriority.High,
            state,
            At(0),
            ValueAtRaise: 2.4,
            Message: "Yastık düşük",
            OperatorAction: "Çek valfi kontrol et");

    private static DateTime At(int seconds) =>
        new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);
}
