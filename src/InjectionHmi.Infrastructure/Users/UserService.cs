using InjectionHmi.Core.Common;
using InjectionHmi.Core.Users;
using InjectionHmi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Users;

internal sealed class UserService(
    IDbContextFactory<HmiDbContext> contextFactory,
    IPasswordHasher passwordHasher,
    IClock clock) : IUserService
{
    // Demo kullanıcıları (kurgu adlar; gerçek kişi adı kullanılmaz).
    private const string DemoSupervisorUserName = "Supervisor01";
    private const string DemoSupervisorDisplayName = "Vardiya Amiri 01";
    private const string DemoProcessEngineerUserName = "ProcessEng01";
    private const string DemoProcessEngineerDisplayName = "Proses Yetkilisi 01";

    public async Task<IReadOnlyList<UserSummary>> GetUsersAsync(CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
        DateTime nowUtc = clock.UtcNow;

        List<User> users = await context.Users
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        // Rol metin olarak saklandığı için sıralama bellekte, rolün sırasına göre yapılır.
        return users
            .OrderBy(user => user.Role)
            .ThenBy(user => user.UserName, StringComparer.Ordinal)
            .Select(user => new UserSummary(
                user.Id,
                user.UserName,
                user.DisplayName,
                user.Role,
                user.AssignedMachineId,
                user.IsActive,
                user.IsLockedOut(nowUtc),
                user.LastLoginAt))
            .ToArray();
    }

    public async Task<Result> CreateUserAsync(NewUser user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);

        Result secretResult = CredentialRules.ValidateSecret(user.Role, user.Secret);

        if (secretResult.IsFailure)
        {
            return secretResult;
        }

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        Result added = await AddUserAsync(context, user, cancellationToken);

        if (added.IsFailure)
        {
            return added;
        }

        await context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> SetActiveAsync(int userId, bool isActive, CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        User? user = await context.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        if (!isActive && user.Role == UserRole.Administrator)
        {
            bool hasOtherAdministrator = await context.Users.AnyAsync(
                candidate => candidate.Id != userId && candidate.IsActive && candidate.Role == UserRole.Administrator,
                cancellationToken);

            if (!hasOtherAdministrator)
            {
                return Result.Failure(UserErrors.LastAdministrator);
            }
        }

        if (isActive)
        {
            user.Activate();
        }
        else
        {
            user.Deactivate();
        }

        await context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ResetCredentialAsync(int userId, string secret, CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        User? user = await context.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        Result secretResult = CredentialRules.ValidateSecret(user.Role, secret);

        if (secretResult.IsFailure)
        {
            return secretResult;
        }

        user.ChangeCredential(passwordHasher.Hash(secret));
        await context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<int>> CreateDemoUsersAsync(
        string operatorPin,
        string staffPassword,
        CancellationToken cancellationToken)
    {
        Result pinResult = CredentialRules.ValidatePin(operatorPin);

        if (pinResult.IsFailure)
        {
            return Result<int>.Failure(pinResult.Error);
        }

        Result passwordResult = CredentialRules.ValidatePassword(staffPassword);

        if (passwordResult.IsFailure)
        {
            return Result<int>.Failure(passwordResult.Error);
        }

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var machines = await context.Machines
            .AsNoTracking()
            .OrderBy(machine => machine.Id)
            .Select(machine => new { machine.Id, machine.Code })
            .ToListAsync(cancellationToken);

        // Her makineye bir operatör: IMM01 → Operator01 …
        var demoUsers = machines
            .Select((machine, index) => new NewUser(
                $"Operator{index + 1:00}",
                $"Operatör {index + 1:00} ({machine.Code})",
                UserRole.Operator,
                machine.Id,
                operatorPin))
            .Append(new NewUser(DemoSupervisorUserName, DemoSupervisorDisplayName, UserRole.ShiftSupervisor, null, staffPassword))
            .Append(new NewUser(DemoProcessEngineerUserName, DemoProcessEngineerDisplayName, UserRole.ProcessEngineer, null, staffPassword))
            .ToList();

        int createdCount = 0;

        foreach (NewUser demoUser in demoUsers)
        {
            Result added = await AddUserAsync(context, demoUser, cancellationToken);

            // Var olan kullanıcı adı atlanır (demo tekrar çalıştırılabilir).
            if (added.IsSuccess)
            {
                createdCount++;
            }
            else if (added.Error != UserErrors.DuplicateUserName)
            {
                return Result<int>.Failure(added.Error);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(createdCount);
    }

    private async Task<Result> AddUserAsync(HmiDbContext context, NewUser user, CancellationToken cancellationToken)
    {
        if (await context.Users.AnyAsync(candidate => candidate.UserName == user.UserName, cancellationToken))
        {
            return Result.Failure(UserErrors.DuplicateUserName);
        }

        if (user.Role == UserRole.Operator
            && user.AssignedMachineId is { } machineId
            && !await context.Machines.AnyAsync(machine => machine.Id == machineId, cancellationToken))
        {
            return Result.Failure(UserErrors.MachineNotFound);
        }

        Result<User> created = User.Create(
            user.UserName,
            user.DisplayName,
            user.Role,
            user.AssignedMachineId,
            passwordHasher.Hash(user.Secret),
            clock.UtcNow);

        if (created.IsFailure)
        {
            return Result.Failure(created.Error);
        }

        context.Users.Add(created.Value);
        return Result.Success();
    }
}
