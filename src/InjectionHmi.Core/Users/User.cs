using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Users;

/// <summary>
/// Uygulama kullanıcısı. Operatörler bir makineye atanır ve PIN ile, diğer roller parola ile
/// giriş yapar. Art arda hatalı denemede hesap bir süre kilitlenir.
/// </summary>
public sealed class User
{
    public const int MaxFailedAttempts = 5;

    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

    // EF Core için
    private User()
    {
    }

    public int Id { get; private set; }

    public string UserName { get; private set; } = string.Empty;

    public string DisplayName { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public string CredentialHash { get; private set; } = string.Empty;

    public string CredentialSalt { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public int FailedAttemptCount { get; private set; }

    public DateTime? LockedUntil { get; private set; }

    /// <summary>Operatörün çalıştığı makine; diğer rollerde null.</summary>
    public int? AssignedMachineId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public PasswordHash Credential => new(CredentialHash, CredentialSalt);

    public static Result<User> Create(
        string userName,
        string displayName,
        UserRole role,
        int? assignedMachineId,
        PasswordHash credential,
        DateTime createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(credential);

        Result validation = Validate(userName, displayName, role, assignedMachineId);

        if (validation.IsFailure)
        {
            return Result<User>.Failure(validation.Error);
        }

        return Result<User>.Success(new User
        {
            UserName = userName,
            DisplayName = displayName.Trim(),
            Role = role,
            AssignedMachineId = role == UserRole.Operator ? assignedMachineId : null,
            CredentialHash = credential.Hash,
            CredentialSalt = credential.Salt,
            IsActive = true,
            CreatedAt = createdAtUtc,
        });
    }

    public bool IsLockedOut(DateTime nowUtc) => LockedUntil is { } lockedUntil && lockedUntil > nowUtc;

    public void RegisterFailedLogin(DateTime nowUtc)
    {
        // Kilit süresi dolduysa sayaç sıfırdan başlar.
        if (LockedUntil is { } lockedUntil && lockedUntil <= nowUtc)
        {
            LockedUntil = null;
            FailedAttemptCount = 0;
        }

        FailedAttemptCount++;

        if (FailedAttemptCount >= MaxFailedAttempts)
        {
            LockedUntil = nowUtc + LockoutDuration;
        }
    }

    public void RegisterSuccessfulLogin(DateTime nowUtc)
    {
        FailedAttemptCount = 0;
        LockedUntil = null;
        LastLoginAt = nowUtc;
    }

    /// <summary>PIN/parola sıfırlanır; kilit de kaldırılır.</summary>
    public void ChangeCredential(PasswordHash credential)
    {
        ArgumentNullException.ThrowIfNull(credential);

        CredentialHash = credential.Hash;
        CredentialSalt = credential.Salt;
        FailedAttemptCount = 0;
        LockedUntil = null;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private static Result Validate(string userName, string displayName, UserRole role, int? assignedMachineId)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        Result userNameResult = CredentialRules.ValidateUserName(userName);

        if (userNameResult.IsFailure)
        {
            return userNameResult;
        }

        Result displayNameResult = CredentialRules.ValidateDisplayName(displayName);

        if (displayNameResult.IsFailure)
        {
            return displayNameResult;
        }

        return role == UserRole.Operator && assignedMachineId is null or <= 0
            ? Result.Failure(UserErrors.MachineRequired)
            : Result.Success();
    }
}
