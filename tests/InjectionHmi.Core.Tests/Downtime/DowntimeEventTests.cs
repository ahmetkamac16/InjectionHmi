using InjectionHmi.Core.Downtime;

namespace InjectionHmi.Core.Tests.Downtime;

public sealed class DowntimeEventTests
{
    private static readonly DateTime _start = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Start_IsOpenWithoutReason()
    {
        DowntimeEvent downtime = DowntimeEvent.Start(1, _start);

        Assert.True(downtime.IsOpen);
        Assert.Null(downtime.ReasonId);
    }

    [Fact]
    public void End_SetsDuration()
    {
        DowntimeEvent downtime = DowntimeEvent.Start(1, _start);

        downtime.End(_start.AddMinutes(12));

        Assert.False(downtime.IsOpen);
        Assert.Equal(TimeSpan.FromMinutes(12), downtime.GetDuration(_start.AddHours(1)));
    }

    [Fact]
    public void End_BeforeStart_Throws()
    {
        DowntimeEvent downtime = DowntimeEvent.Start(1, _start);

        Assert.Throws<ArgumentOutOfRangeException>(() => downtime.End(_start.AddSeconds(-1)));
    }

    [Fact]
    public void AssignReason_CanBeCorrected()
    {
        DowntimeEvent downtime = DowntimeEvent.Start(1, _start);

        downtime.AssignReason(4, "Operator01", _start.AddMinutes(1));
        downtime.AssignReason(6, "Operator01", _start.AddMinutes(2));

        Assert.Equal(6, downtime.ReasonId);
        Assert.Equal(_start.AddMinutes(2), downtime.ReasonAssignedAt);
    }
}
