using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Users;

/// <summary>
/// Kullanıcı adı, PIN ve parola kuralları. PIN dokunmatik tuş takımıyla girilir (yalnızca rakam).
/// </summary>
public static class CredentialRules
{
    public const int MinUserNameLength = 3;
    public const int MaxUserNameLength = 32;
    public const int MaxDisplayNameLength = 64;
    public const int MinPinLength = 4;
    public const int MaxPinLength = 6;
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

    public static Result ValidateUserName(string? userName)
    {
        bool isValid = userName is { Length: >= MinUserNameLength and <= MaxUserNameLength }
            && userName.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '_');

        return isValid ? Result.Success() : Result.Failure(UserErrors.InvalidUserName);
    }

    public static Result ValidateDisplayName(string? displayName) =>
        string.IsNullOrWhiteSpace(displayName) || displayName.Length > MaxDisplayNameLength
            ? Result.Failure(UserErrors.InvalidDisplayName)
            : Result.Success();

    public static Result ValidateSecret(UserRole role, string? secret) =>
        RolePermissions.UsesPin(role) ? ValidatePin(secret) : ValidatePassword(secret);

    public static Result ValidatePin(string? pin) =>
        pin is { Length: >= MinPinLength and <= MaxPinLength } && pin.All(char.IsAsciiDigit)
            ? Result.Success()
            : Result.Failure(UserErrors.InvalidPin);

    public static Result ValidatePassword(string? password) =>
        password is { Length: >= MinPasswordLength and <= MaxPasswordLength } && !string.IsNullOrWhiteSpace(password)
            ? Result.Success()
            : Result.Failure(UserErrors.InvalidPassword);
}
