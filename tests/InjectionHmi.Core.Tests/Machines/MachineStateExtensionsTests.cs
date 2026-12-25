using InjectionHmi.Core.Machines;

namespace InjectionHmi.Core.Tests.Machines;

public sealed class MachineStateExtensionsTests
{
    [Theory]
    [InlineData(MachineState.Unknown, false)]
    [InlineData(MachineState.Running, false)]
    [InlineData(MachineState.Idle, true)]
    [InlineData(MachineState.Setup, true)]
    [InlineData(MachineState.Fault, true)]
    public void IsStopped_OnlyForStopStates(MachineState state, bool expected)
    {
        Assert.Equal(expected, state.IsStopped());
    }
}
