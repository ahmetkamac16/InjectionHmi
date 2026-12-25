using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Synchronization;

namespace InjectionHmi.Core.Tests.Synchronization;

public sealed class AlarmUrgencyTests
{
    [Fact]
    public void OrderByUrgency_UnacknowledgedComeFirst()
    {
        AlarmSnapshot acknowledgedHigh = CreateAlarm(1, AlarmPriority.High, AlarmState.ActiveAcknowledged, 0);
        AlarmSnapshot unacknowledgedLow = CreateAlarm(2, AlarmPriority.Low, AlarmState.ActiveUnacknowledged, 0);

        IReadOnlyList<AlarmSnapshot> ordered = new[] { acknowledgedHigh, unacknowledgedLow }.OrderByUrgency();

        Assert.Equal(new long[] { 2, 1 }, ordered.Select(alarm => alarm.EventId));
    }

    [Fact]
    public void OrderByUrgency_ActiveBeforeClearedWhenBothUnacknowledged()
    {
        AlarmSnapshot cleared = CreateAlarm(1, AlarmPriority.High, AlarmState.ClearedUnacknowledged, 10);
        AlarmSnapshot active = CreateAlarm(2, AlarmPriority.Low, AlarmState.ActiveUnacknowledged, 0);

        IReadOnlyList<AlarmSnapshot> ordered = new[] { cleared, active }.OrderByUrgency();

        Assert.Equal(new long[] { 2, 1 }, ordered.Select(alarm => alarm.EventId));
    }

    [Fact]
    public void OrderByUrgency_HigherPriorityThenNewer()
    {
        AlarmSnapshot oldMedium = CreateAlarm(1, AlarmPriority.Medium, AlarmState.ActiveUnacknowledged, 0);
        AlarmSnapshot newMedium = CreateAlarm(2, AlarmPriority.Medium, AlarmState.ActiveUnacknowledged, 30);
        AlarmSnapshot high = CreateAlarm(3, AlarmPriority.High, AlarmState.ActiveUnacknowledged, 0);

        IReadOnlyList<AlarmSnapshot> ordered = new[] { oldMedium, newMedium, high }.OrderByUrgency();

        Assert.Equal(new long[] { 3, 2, 1 }, ordered.Select(alarm => alarm.EventId));
    }

    private static AlarmSnapshot CreateAlarm(long eventId, AlarmPriority priority, AlarmState state, int raisedAfterSeconds) =>
        new(
            eventId,
            DefinitionId: 1,
            Code: "IMM01.Test",
            TagId: 1,
            MachineId: 1,
            priority,
            state,
            new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(raisedAfterSeconds),
            ValueAtRaise: 0,
            Message: "Test",
            OperatorAction: "Test aksiyonu");
}
