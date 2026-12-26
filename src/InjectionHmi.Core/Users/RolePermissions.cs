namespace InjectionHmi.Core.Users;

public static class RolePermissions
{
    private static readonly Permission[] _operatorPermissions =
    [
        Permission.AcknowledgeAlarms,
        Permission.EnterDowntimeReason,
        Permission.EnterManualScrap,
    ];

    private static readonly Permission[] _supervisorPermissions =
    [
        .. _operatorPermissions,
        Permission.ViewLine,
        Permission.ViewAllStations,
    ];

    private static readonly Permission[] _processEngineerPermissions =
    [
        .. _supervisorPermissions,
        Permission.ControlSimulation,
    ];

    private static readonly Permission[] _administratorPermissions = Enum.GetValues<Permission>();

    public static IReadOnlyList<Permission> GetPermissions(UserRole role) => role switch
    {
        UserRole.Operator => _operatorPermissions,
        UserRole.ShiftSupervisor => _supervisorPermissions,
        UserRole.ProcessEngineer => _processEngineerPermissions,
        UserRole.Administrator => _administratorPermissions,
        _ => [],
    };

    public static bool Has(UserRole role, Permission permission) => GetPermissions(role).Contains(permission);

    /// <summary>Operatörler PIN ile, diğer roller parola ile giriş yapar.</summary>
    public static bool UsesPin(UserRole role) => role == UserRole.Operator;
}
