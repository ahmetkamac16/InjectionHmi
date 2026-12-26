using InjectionHmi.Core.Common;
using InjectionHmi.Core.Users;
using InjectionHmi.WinForms.Hosting;

namespace InjectionHmi.WinForms.Presenters;

/// <summary>
/// Kullanıcı yönetimi komutları. Her komut, giriş yapmış kullanıcının yetkisi kontrol edilerek çalışır.
/// </summary>
internal sealed class UserAdministrationPresenter(IUserService userService, UserSessionContext sessionContext)
{
    public int? CurrentUserId => sessionContext.Current?.UserId;

    public async Task<IReadOnlyList<UserSummary>> GetUsersAsync(CancellationToken cancellationToken) =>
        sessionContext.Has(Permission.ManageUsers)
            ? await userService.GetUsersAsync(cancellationToken)
            : Array.Empty<UserSummary>();

    public Task<Result> CreateUserAsync(NewUser user, CancellationToken cancellationToken) =>
        Authorize() ?? userService.CreateUserAsync(user, cancellationToken);

    public Task<Result> SetActiveAsync(int userId, bool isActive, CancellationToken cancellationToken) =>
        Authorize() ?? userService.SetActiveAsync(userId, isActive, cancellationToken);

    public Task<Result> ResetCredentialAsync(int userId, string secret, CancellationToken cancellationToken) =>
        Authorize() ?? userService.ResetCredentialAsync(userId, secret, cancellationToken);

    public Task<Result<int>> CreateDemoUsersAsync(string operatorPin, string staffPassword, CancellationToken cancellationToken) =>
        sessionContext.Has(Permission.ManageUsers)
            ? userService.CreateDemoUsersAsync(operatorPin, staffPassword, cancellationToken)
            : Task.FromResult(Result<int>.Failure(UserErrors.PermissionDenied));

    private Task<Result>? Authorize() =>
        sessionContext.Has(Permission.ManageUsers)
            ? null
            : Task.FromResult(Result.Failure(UserErrors.PermissionDenied));
}
