namespace InjectionHmi.Core.Users;

/// <summary>
/// Giriş ekranında ve kullanıcı yönetiminde listelenen kullanıcı (hash içermez).
/// </summary>
public sealed record UserSummary(
    int Id,
    string UserName,
    string DisplayName,
    UserRole Role,
    int? AssignedMachineId,
    bool IsActive,
    bool IsLockedOut,
    DateTime? LastLoginAt)
{
    public bool UsesPin => RolePermissions.UsesPin(Role);
}
