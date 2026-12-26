using InjectionHmi.Core.Common;
using InjectionHmi.Core.Users;
using InjectionHmi.Infrastructure.Security;
using InjectionHmi.Infrastructure.Tests.Support;
using InjectionHmi.Infrastructure.Users;

namespace InjectionHmi.Infrastructure.Tests.Users;

[Collection(DatabaseCollection.Name)]
public sealed class AuthenticationServiceTests(DatabaseFixture fixture) : IAsyncLifetime
{
    // Testlere özel, kurgu değerler.
    private const string AdminPassword = "test-admin-pass";
    private const string OperatorPin = "4821";

    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    private readonly Pbkdf2PasswordHasher _hasher = new();

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreateInitialAdministratorAsync_OnlyWorksOnce()
    {
        AuthenticationService service = CreateService();

        Assert.True(await service.IsSetupRequiredAsync(CancellationToken.None));

        Result first = await service.CreateInitialAdministratorAsync("admin", "Yönetici", AdminPassword, CancellationToken.None);
        Result second = await service.CreateInitialAdministratorAsync("admin2", "Yönetici 2", AdminPassword, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.Equal(UserErrors.SetupAlreadyCompleted, second.Error);
        Assert.False(await service.IsSetupRequiredAsync(CancellationToken.None));
    }

    [Fact]
    public async Task SignInAsync_CorrectPin_ReturnsSession()
    {
        await CreateOperatorAsync();

        Result<UserSession> result = await CreateService().SignInAsync("Operator01", OperatorPin, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(UserRole.Operator, result.Value.Role);
        Assert.Equal(SeedIds.Imm01, result.Value.AssignedMachineId);
    }

    [Fact]
    public async Task SignInAsync_WrongPinFiveTimes_LocksAccount()
    {
        await CreateOperatorAsync();
        AuthenticationService service = CreateService();
        Result<UserSession>? last = null;

        for (int attempt = 0; attempt < User.MaxFailedAttempts; attempt++)
        {
            last = await service.SignInAsync("Operator01", "0000", CancellationToken.None);
        }

        Result<UserSession> afterLock = await service.SignInAsync("Operator01", OperatorPin, CancellationToken.None);

        Assert.Equal(UserErrors.LockedOut, last!.Error);
        Assert.Equal(UserErrors.LockedOut, afterLock.Error);
    }

    [Fact]
    public async Task SignInAsync_UnknownUser_ReturnsSameErrorAsWrongSecret()
    {
        Result<UserSession> result = await CreateService().SignInAsync("nobody", OperatorPin, CancellationToken.None);

        Assert.Equal(UserErrors.InvalidCredentials, result.Error);
    }

    private AuthenticationService CreateService() => new(fixture.ContextFactory, _hasher, new FixedClock(_now));

    private async Task CreateOperatorAsync()
    {
        var userService = new UserService(fixture.ContextFactory, _hasher, new FixedClock(_now));
        Result result = await userService.CreateUserAsync(
            new NewUser("Operator01", "Operatör 01", UserRole.Operator, SeedIds.Imm01, OperatorPin),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
    }
}
