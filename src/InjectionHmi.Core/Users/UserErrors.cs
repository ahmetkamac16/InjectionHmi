using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Users;

public static class UserErrors
{
    public static readonly Error InvalidUserName = new(
        "User.InvalidUserName",
        $"The user name must be 3-{CredentialRules.MaxUserNameLength} letters, digits, '.', '-' or '_'.");

    public static readonly Error InvalidDisplayName = new(
        "User.InvalidDisplayName",
        "The display name is required.");

    public static readonly Error DuplicateUserName = new(
        "User.DuplicateUserName",
        "A user with this name already exists.");

    public static readonly Error InvalidPin = new(
        "User.InvalidPin",
        $"The PIN must be {CredentialRules.MinPinLength}-{CredentialRules.MaxPinLength} digits.");

    public static readonly Error InvalidPassword = new(
        "User.InvalidPassword",
        $"The password must be at least {CredentialRules.MinPasswordLength} characters.");

    public static readonly Error InvalidCredentials = new(
        "User.InvalidCredentials",
        "The user name or the PIN/password is wrong.");

    public static readonly Error LockedOut = new(
        "User.LockedOut",
        "The account is locked after too many failed attempts.");

    public static readonly Error Inactive = new(
        "User.Inactive",
        "The account is deactivated.");

    public static readonly Error MachineRequired = new(
        "User.MachineRequired",
        "An operator must be assigned to a machine.");

    public static readonly Error MachineNotFound = new(
        "User.MachineNotFound",
        "The assigned machine does not exist.");

    public static readonly Error NotFound = new(
        "User.NotFound",
        "The user does not exist.");

    public static readonly Error SetupAlreadyCompleted = new(
        "User.SetupAlreadyCompleted",
        "The first administrator has already been created.");

    public static readonly Error PermissionDenied = new(
        "User.PermissionDenied",
        "The signed-in user is not allowed to do this.");

    public static readonly Error LastAdministrator = new(
        "User.LastAdministrator",
        "The last active administrator cannot be deactivated.");
}
