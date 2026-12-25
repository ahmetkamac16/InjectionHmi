using InjectionHmi.Core.Machines;

namespace InjectionHmi.Core.Tests.Machines;

public sealed class MachineStateLogTests
{
    [Fact]
    public void GetDuration_OpenLog_UsesCurrentTime()
    {
        MachineStateLog log = MachineStateLog.Start(1, MachineState.Running, At(0));

        Assert.Equal(TimeSpan.FromSeconds(90), log.GetDuration(At(90)));
        Assert.True(log.IsOpen);
    }

    [Fact]
    public void GetDuration_ClosedLog_UsesEndTime()
    {
        MachineStateLog log = MachineStateLog.Start(1, MachineState.Running, At(0));
        log.Close(At(60));

        Assert.Equal(TimeSpan.FromSeconds(60), log.GetDuration(At(500)));
        Assert.False(log.IsOpen);
    }

    [Fact]
    public void Close_Twice_Throws()
    {
        MachineStateLog log = MachineStateLog.Start(1, MachineState.Running, At(0));
        log.Close(At(60));

        Assert.Throws<InvalidOperationException>(() => log.Close(At(70)));
    }

    [Fact]
    public void Close_BeforeStart_Throws()
    {
        MachineStateLog log = MachineStateLog.Start(1, MachineState.Running, At(60));

        Assert.Throws<ArgumentOutOfRangeException>(() => log.Close(At(30)));
    }

    private static DateTime At(int seconds) =>
        new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);
}
