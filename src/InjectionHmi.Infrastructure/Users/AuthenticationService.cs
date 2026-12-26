using InjectionHmi.Core.Common;
using InjectionHmi.Core.Users;
using InjectionHmi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Users;

internal sealed class AuthenticationService(
    IDbContextFactory<HmiDbContext> contextFactory,
    IPasswordHasher passwordHasher,
    IClock clock) : IAuthenticationService
{
    public async Task<bool> IsSetupRequiredAsync(CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return !await context.Users.AnyAsync(cancellationToken);
    }

    public async Task<Result> CreateInitialAdministratorAsync(
        string userName,
        string displayName,
        string password,
        CancellationToken cancellationToken)
    {
        Result passwordResult = CredentialRules.ValidatePassword(password);

        if (passwordResult.IsFailure)
        {
            return passwordResult;
        }

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        if (await context.Users.AnyAsync(cancellationToken))
        {
            return Result.Failure(UserErrors.SetupAlreadyCompleted);
        }

        Result<User> user = User.Create(
            userName,
            displayName,
            UserRole.Administrator,
            assignedMachineId: null,
            passwordHasher.Hash(password),
            clock.UtcNow);

        if (user.IsFailure)
        {
            return Result.Failure(user.Error);
        }

        context.Users.Add(user.Value);
        await context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<UserSession>> SignInAsync(string userName, string secret, CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        User? user = await context.Users.SingleOrDefaultAsync(candidate => candidate.UserName == userName, cancellationToken);
        DateTime nowUtc = clock.UtcNow;

        // Kullanıcı yoksa da aynı hata döner; hangi kullanıcı adlarının var olduğu sızmasın.
        if (user is null)
        {
            return Result<UserSession>.Failure(UserErrors.InvalidCredentials);
        }

        if (!user.IsActive)
        {
            return Result<UserSession>.Failure(UserErrors.Inactive);
        }

        if (user.IsLockedOut(nowUtc))
        {
            return Result<UserSession>.Failure(UserErrors.LockedOut);
        }

        if (!passwordHasher.Verify(secret, user.Credential))
        {
            user.RegisterFailedLogin(nowUtc);
            await context.SaveChangesAsync(cancellationToken);

            return Result<UserSession>.Failure(
                user.IsLockedOut(nowUtc) ? UserErrors.LockedOut : UserErrors.InvalidCredentials);
        }

        user.RegisterSuccessfulLogin(nowUtc);
        await context.SaveChangesAsync(cancellationToken);

        return Result<UserSession>.Success(
            new UserSession(user.Id, user.UserName, user.DisplayName, user.Role, user.AssignedMachineId));
    }
}
