using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Users;

public interface IAuthenticationService
{
    /// <summary>Hiç kullanıcı yoksa ilk admin oluşturulmalıdır.</summary>
    Task<bool> IsSetupRequiredAsync(CancellationToken cancellationToken);

    /// <summary>Yalnızca hiç kullanıcı yokken çalışır; repoda varsayılan parola yoktur.</summary>
    Task<Result> CreateInitialAdministratorAsync(
        string userName,
        string displayName,
        string password,
        CancellationToken cancellationToken);

    Task<Result<UserSession>> SignInAsync(string userName, string secret, CancellationToken cancellationToken);
}
