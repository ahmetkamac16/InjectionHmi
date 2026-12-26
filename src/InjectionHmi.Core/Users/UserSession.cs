namespace InjectionHmi.Core.Users;

/// <summary>
/// Giriş yapmış kullanıcı. Ekranlar yetki kontrolünü bunun üzerinden yapar.
/// </summary>
public sealed record UserSession(
    int UserId,
    string UserName,
    string DisplayName,
    UserRole Role,
    int? AssignedMachineId)
{
    public bool Has(Permission permission) => RolePermissions.Has(Role, permission);

    /// <summary>Bu kullanıcı verilen makinenin istasyonunu açabilir mi?</summary>
    public bool CanOpenStation(int machineId) =>
        Has(Permission.ViewAllStations) || AssignedMachineId == machineId;
}
