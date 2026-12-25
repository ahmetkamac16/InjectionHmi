using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Machines;

namespace InjectionHmi.Core.Tests.Kpi;

public sealed class RunTimeCalculatorTests
{
    [Fact]
    public void GetRunTime_CountsOnlyRunningPartsInsideWindow()
    {
        MachineStateLog runningBeforeWindow = Closed(MachineState.Running, startMinute: -30, endMinute: 20);
        MachineStateLog idle = Closed(MachineState.Idle, startMinute: 20, endMinute: 30);
        MachineStateLog runningOpen = MachineStateLog.Start(1, MachineState.Running, At(30));

        TimeSpan runTime = RunTimeCalculator.GetRunTime(
            [runningBeforeWindow, idle, runningOpen],
            At(0),
            At(60));

        // 0–20 dk çalışma + 30–60 dk açık kayıt = 50 dk
        Assert.Equal(TimeSpan.FromMinutes(50), runTime);
    }

    [Fact]
    public void GetRunTime_EmptyWindow_ReturnsZero()
    {
        MachineStateLog running = MachineStateLog.Start(1, MachineState.Running, At(0));

        Assert.Equal(TimeSpan.Zero, RunTimeCalculator.GetRunTime([running], At(10), At(10)));
    }

    private static MachineStateLog Closed(MachineState state, int startMinute, int endMinute)
    {
        MachineStateLog log = MachineStateLog.Start(1, state, At(startMinute));
        log.Close(At(endMinute));
        return log;
    }

    private static DateTime At(int minutes) =>
        new DateTime(2026, 12, 26, 8, 0, 0, DateTimeKind.Utc).AddMinutes(minutes);
}
