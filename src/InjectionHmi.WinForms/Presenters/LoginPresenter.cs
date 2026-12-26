using InjectionHmi.Core.Common;
using InjectionHmi.Core.Users;
using InjectionHmi.WinForms.Hosting;

namespace InjectionHmi.WinForms.Presenters;

/// <summary>
/// Giriş ve ilk kurulum: kullanıcı listesi, giriş denemesi ve ilk admin hesabının oluşturulması.
/// </summary>
internal sealed class LoginPresenter(
    IAuthenticationService authenticationService,
    IUserService userService,
    UserSessionContext sessionContext)
{
    public Task<bool> IsSetupRequiredAsync(CancellationToken cancellationToken) =>
        authenticationService.IsSetupRequiredAsync(cancellationToken);

    /// <summary>Giriş ekranında yalnızca aktif kullanıcılar listelenir.</summary>
    public async Task<IReadOnlyList<UserSummary>> GetSignInUsersAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<UserSummary> users = await userService.GetUsersAsync(cancellationToken);
        return users.Where(user => user.IsActive).ToArray();
    }

    public async Task<Result> SignInAsync(string userName, string secret, CancellationToken cancellationToken)
    {
        Result<UserSession> result = await authenticationService.SignInAsync(userName, secret, cancellationToken);

        if (result.IsFailure)
        {
            return Result.Failure(result.Error);
        }

        sessionContext.SignIn(result.Value);
        return Result.Success();
    }

    public Task<Result> CreateInitialAdministratorAsync(
        string userName,
        string displayName,
        string password,
        CancellationToken cancellationToken) =>
        authenticationService.CreateInitialAdministratorAsync(userName, displayName, password, cancellationToken);
}
