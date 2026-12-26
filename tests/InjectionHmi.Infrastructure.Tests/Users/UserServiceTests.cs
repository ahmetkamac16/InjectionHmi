using InjectionHmi.Core.Common;
using InjectionHmi.Core.Users;
using InjectionHmi.Infrastructure.Security;
using InjectionHmi.Infrastructure.Tests.Support;
using InjectionHmi.Infrastructure.Users;

namespace InjectionHmi.Infrastructure.Tests.Users;

[Collection(DatabaseCollection.Name)]
public sealed class UserServiceTests(DatabaseFixture fixture) : IAsyncLifetime
{
    // Testlere özel, kurgu değerler.
    private const string StaffPassword = "test-staff-pass";
    private const string OperatorPin = "4821";

    private static readonly DateTime _now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreateUserAsync_DuplicateUserName_Fails()
    {
        UserService service = CreateService();
        var user = new NewUser("Supervisor01", "Vardiya Amiri", UserRole.ShiftSupervisor, null, StaffPassword);

        Result first = await service.CreateUserAsync(user, CancellationToken.None);
        Result second = await service.CreateUserAsync(user, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.Equal(UserErrors.DuplicateUserName, second.Error);
    }

    [Fact]
    public async Task CreateUserAsync_OperatorWithPassword_Fails()
    {
        Result result = await CreateService().CreateUserAsync(
            new NewUser("Operator01", "Operatör", UserRole.Operator, SeedIds.Imm01, StaffPassword),
            CancellationToken.None);

        Assert.Equal(UserErrors.InvalidPin, result.Error);
    }

    [Fact]
    public async Task CreateDemoUsersAsync_CreatesOperatorPerMachineAndSkipsExisting()
    {
        UserService service = CreateService();

        Result<int> first = await service.CreateDemoUsersAsync(OperatorPin, StaffPassword, CancellationToken.None);
        Result<int> second = await service.CreateDemoUsersAsync(OperatorPin, StaffPassword, CancellationToken.None);
        IReadOnlyList<UserSummary> users = await service.GetUsersAsync(CancellationToken.None);

        Assert.Equal(SeedIds.MachineCount + 2, first.Value);
        Assert.Equal(0, second.Value);
        Assert.Equal(SeedIds.MachineCount, users.Count(user => user.Role == UserRole.Operator));
        Assert.Contains(users, user => user.UserName == "Operator01" && user.AssignedMachineId == SeedIds.Imm01);
    }

    [Fact]
    public async Task SetActiveAsync_LastAdministrator_CannotBeDeactivated()
    {
        var authentication = new AuthenticationService(fixture.ContextFactory, new Pbkdf2PasswordHasher(), new FixedClock(_now));
        await authentication.CreateInitialAdministratorAsync("admin", "Yönetici", StaffPassword, CancellationToken.None);
        UserService service = CreateService();
        UserSummary admin = (await service.GetUsersAsync(CancellationToken.None)).Single();

        Result result = await service.SetActiveAsync(admin.Id, isActive: false, CancellationToken.None);

        Assert.Equal(UserErrors.LastAdministrator, result.Error);
    }

    private UserService CreateService() => new(fixture.ContextFactory, new Pbkdf2PasswordHasher(), new FixedClock(_now));
}
