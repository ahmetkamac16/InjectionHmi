using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Users;

public interface IUserService
{
    Task<IReadOnlyList<UserSummary>> GetUsersAsync(CancellationToken cancellationToken);

    Task<Result> CreateUserAsync(NewUser user, CancellationToken cancellationToken);

    Task<Result> SetActiveAsync(int userId, bool isActive, CancellationToken cancellationToken);

    Task<Result> ResetCredentialAsync(int userId, string secret, CancellationToken cancellationToken);

    /// <summary>
    /// Sunum için kurgu demo kullanıcıları: her makineye bir operatör, bir vardiya amiri ve bir
    /// proses yetkilisi. PIN ve parolayı o an admin verir; var olan kullanıcı adları atlanır.
    /// </summary>
    /// <returns>Oluşturulan kullanıcı sayısı.</returns>
    Task<Result<int>> CreateDemoUsersAsync(string operatorPin, string staffPassword, CancellationToken cancellationToken);
}
