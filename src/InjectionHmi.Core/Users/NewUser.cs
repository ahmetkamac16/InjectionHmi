namespace InjectionHmi.Core.Users;

/// <summary>Kullanıcı yönetiminden eklenen yeni kullanıcının bilgileri.</summary>
public sealed record NewUser(
    string UserName,
    string DisplayName,
    UserRole Role,
    int? AssignedMachineId,
    string Secret)
{
    public override string ToString() => $"NewUser {{ UserName = {UserName}, Role = {Role} }}";
}
