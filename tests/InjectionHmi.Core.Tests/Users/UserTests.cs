using InjectionHmi.Core.Common;
using InjectionHmi.Core.Users;

namespace InjectionHmi.Core.Tests.Users;

public sealed class UserTests
{
    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly PasswordHash _credential = new("hash", "salt");

    [Fact]
    public void Create_OperatorWithoutMachine_Fails()
    {
        Result<User> result = User.Create("Operator01", "Operatör 01", UserRole.Operator, null, _credential, _now);

        Assert.Equal(UserErrors.MachineRequired, result.Error);
    }

    [Fact]
    public void Create_SupervisorWithMachine_DropsMachine()
    {
        Result<User> result = User.Create("Supervisor01", "Vardiya Amiri", UserRole.ShiftSupervisor, 1, _credential, _now);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.AssignedMachineId);
        Assert.True(result.Value.IsActive);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("has space")]
    [InlineData("ümit")]
    public void Create_InvalidUserName_Fails(string userName)
    {
        Result<User> result = User.Create(userName, "Ad", UserRole.Administrator, null, _credential, _now);

        Assert.Equal(UserErrors.InvalidUserName, result.Error);
    }

    [Fact]
    public void RegisterFailedLogin_FifthAttempt_LocksAccount()
    {
        User user = CreateUser();

        for (int attempt = 1; attempt < User.MaxFailedAttempts; attempt++)
        {
            user.RegisterFailedLogin(_now);
            Assert.False(user.IsLockedOut(_now));
        }

        user.RegisterFailedLogin(_now);

        Assert.True(user.IsLockedOut(_now));
        Assert.False(user.IsLockedOut(_now + User.LockoutDuration));
    }

    [Fact]
    public void RegisterFailedLogin_AfterLockExpired_StartsCountingAgain()
    {
        User user = CreateUser();

        for (int attempt = 0; attempt < User.MaxFailedAttempts; attempt++)
        {
            user.RegisterFailedLogin(_now);
        }

        DateTime later = _now + User.LockoutDuration + TimeSpan.FromSeconds(1);
        user.RegisterFailedLogin(later);

        Assert.Equal(1, user.FailedAttemptCount);
        Assert.False(user.IsLockedOut(later));
    }

    [Fact]
    public void RegisterSuccessfulLogin_ResetsFailures()
    {
        User user = CreateUser();
        user.RegisterFailedLogin(_now);

        user.RegisterSuccessfulLogin(_now.AddSeconds(5));

        Assert.Equal(0, user.FailedAttemptCount);
        Assert.Equal(_now.AddSeconds(5), user.LastLoginAt);
    }

    [Fact]
    public void ChangeCredential_RemovesLock()
    {
        User user = CreateUser();

        for (int attempt = 0; attempt < User.MaxFailedAttempts; attempt++)
        {
            user.RegisterFailedLogin(_now);
        }

        user.ChangeCredential(new PasswordHash("new-hash", "new-salt"));

        Assert.False(user.IsLockedOut(_now));
        Assert.Equal("new-hash", user.CredentialHash);
    }

    private static User CreateUser() =>
        User.Create("Operator01", "Operatör 01", UserRole.Operator, 1, _credential, _now).Value;
}
