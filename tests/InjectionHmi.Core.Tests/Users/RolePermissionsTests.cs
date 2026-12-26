using InjectionHmi.Core.Users;

namespace InjectionHmi.Core.Tests.Users;

public sealed class RolePermissionsTests
{
    [Theory]
    [InlineData(UserRole.Operator, Permission.EnterDowntimeReason, true)]
    [InlineData(UserRole.Operator, Permission.ViewLine, false)]
    [InlineData(UserRole.Operator, Permission.ViewAllStations, false)]
    [InlineData(UserRole.ShiftSupervisor, Permission.ViewLine, true)]
    [InlineData(UserRole.ShiftSupervisor, Permission.ControlSimulation, false)]
    [InlineData(UserRole.ProcessEngineer, Permission.ControlSimulation, true)]
    [InlineData(UserRole.ProcessEngineer, Permission.ManageUsers, false)]
    [InlineData(UserRole.Administrator, Permission.ManageUsers, true)]
    public void Has_FollowsRoleMatrix(UserRole role, Permission permission, bool expected)
    {
        Assert.Equal(expected, RolePermissions.Has(role, permission));
    }

    [Fact]
    public void Administrator_HasEveryPermission()
    {
        Assert.All(Enum.GetValues<Permission>(), permission => Assert.True(RolePermissions.Has(UserRole.Administrator, permission)));
    }

    [Fact]
    public void CanOpenStation_OperatorOnlyOwnMachine()
    {
        var session = new UserSession(1, "Operator01", "Operatör 01", UserRole.Operator, AssignedMachineId: 2);

        Assert.True(session.CanOpenStation(2));
        Assert.False(session.CanOpenStation(3));
    }
}
