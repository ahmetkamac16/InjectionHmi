using InjectionHmi.Core.Machines;

namespace InjectionHmi.Core.Tests.Machines;

public sealed class MachineTests
{
    [Fact]
    public void Create_StartsInUnknownState()
    {
        Machine machine = CreateMachine();

        Assert.Equal(MachineState.Unknown, machine.State);
    }

    [Fact]
    public void ChangeState_ToDifferentState_UpdatesStateAndTime()
    {
        Machine machine = CreateMachine();

        bool changed = machine.ChangeState(MachineState.Running, At(10));

        Assert.True(changed);
        Assert.Equal(MachineState.Running, machine.State);
        Assert.Equal(At(10), machine.StateChangedAt);
    }

    [Fact]
    public void ChangeState_ToSameState_ReturnsFalse()
    {
        Machine machine = CreateMachine();
        machine.ChangeState(MachineState.Running, At(10));

        bool changed = machine.ChangeState(MachineState.Running, At(20));

        Assert.False(changed);
        Assert.Equal(At(10), machine.StateChangedAt);
    }

    [Fact]
    public void ChangeState_EarlierThanPreviousChange_Throws()
    {
        Machine machine = CreateMachine();
        machine.ChangeState(MachineState.Running, At(10));

        Assert.Throws<ArgumentOutOfRangeException>(() => machine.ChangeState(MachineState.Fault, At(5)));
    }

    [Fact]
    public void Create_NonPositiveIdealCycleTime_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Machine.Create("IMM01", "Enjeksiyon 1", "L1", idealCycleTimeSeconds: 0, At(0)));
    }

    private static Machine CreateMachine() =>
        Machine.Create("IMM01", "Enjeksiyon 1", "L1", idealCycleTimeSeconds: 28, At(0));

    private static DateTime At(int seconds) =>
        new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);
}
