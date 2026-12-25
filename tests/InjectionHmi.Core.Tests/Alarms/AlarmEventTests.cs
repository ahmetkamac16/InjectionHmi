using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Tests.Alarms;

public sealed class AlarmEventTests
{
    private const string Operator = "Operator01";

    [Fact]
    public void Raise_StartsActiveAndUnacknowledged()
    {
        AlarmEvent alarm = RaiseAlarm();

        Assert.Equal(AlarmState.ActiveUnacknowledged, alarm.State);
        Assert.True(alarm.IsActive);
        Assert.True(alarm.IsShownInAlarmList);
    }

    [Fact]
    public void Acknowledge_WhenActive_MovesToActiveAcknowledged()
    {
        AlarmEvent alarm = RaiseAlarm();

        Result result = alarm.Acknowledge(Operator, At(10));

        Assert.True(result.IsSuccess);
        Assert.Equal(AlarmState.ActiveAcknowledged, alarm.State);
        Assert.Equal(Operator, alarm.AcknowledgedBy);
        Assert.Equal(At(10), alarm.AcknowledgedAt);
    }

    [Fact]
    public void Clear_WhenAcknowledged_ClosesAlarm()
    {
        AlarmEvent alarm = RaiseAlarm();
        alarm.Acknowledge(Operator, At(10));

        Result result = alarm.Clear(At(20));

        Assert.True(result.IsSuccess);
        Assert.Equal(AlarmState.Closed, alarm.State);
        Assert.False(alarm.IsShownInAlarmList);
    }

    [Fact]
    public void Clear_WhenUnacknowledged_StaysInAlarmList()
    {
        AlarmEvent alarm = RaiseAlarm();

        Result result = alarm.Clear(At(20));

        Assert.True(result.IsSuccess);
        Assert.Equal(AlarmState.ClearedUnacknowledged, alarm.State);
        Assert.False(alarm.IsActive);
        Assert.True(alarm.IsShownInAlarmList);
    }

    [Fact]
    public void Acknowledge_AfterClear_ClosesAlarm()
    {
        AlarmEvent alarm = RaiseAlarm();
        alarm.Clear(At(20));

        Result result = alarm.Acknowledge(Operator, At(30));

        Assert.True(result.IsSuccess);
        Assert.Equal(AlarmState.Closed, alarm.State);
    }

    [Fact]
    public void Acknowledge_Twice_ReturnsAlreadyAcknowledged()
    {
        AlarmEvent alarm = RaiseAlarm();
        alarm.Acknowledge(Operator, At(10));

        Result result = alarm.Acknowledge(Operator, At(15));

        Assert.True(result.IsFailure);
        Assert.Equal(AlarmErrors.AlreadyAcknowledged, result.Error);
    }

    [Fact]
    public void Clear_Twice_ReturnsAlreadyCleared()
    {
        AlarmEvent alarm = RaiseAlarm();
        alarm.Clear(At(10));

        Result result = alarm.Clear(At(15));

        Assert.True(result.IsFailure);
        Assert.Equal(AlarmErrors.AlreadyCleared, result.Error);
    }

    [Fact]
    public void Acknowledge_BeforeRaiseTime_Throws()
    {
        AlarmEvent alarm = RaiseAlarm();

        Assert.Throws<ArgumentOutOfRangeException>(() => alarm.Acknowledge(Operator, At(-5)));
    }

    private static AlarmEvent RaiseAlarm() => AlarmEvent.Raise(alarmDefinitionId: 1, valueAtRaise: 2.4, At(0));

    private static DateTime At(int seconds) =>
        new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);
}
