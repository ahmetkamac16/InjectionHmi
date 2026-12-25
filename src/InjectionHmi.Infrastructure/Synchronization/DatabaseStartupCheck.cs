using System.Data.Common;
using InjectionHmi.Core.Common;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Synchronization;

internal sealed class DatabaseStartupCheck(IDbContextFactory<HmiDbContext> contextFactory) : IDatabaseStartupCheck
{
    public async Task<Result> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

            if (!await context.Database.CanConnectAsync(cancellationToken))
            {
                return Result.Failure(SynchronizationErrors.DatabaseUnavailable);
            }

            IEnumerable<string> pendingMigrations = await context.Database.GetPendingMigrationsAsync(cancellationToken);

            if (pendingMigrations.Any())
            {
                return Result.Failure(SynchronizationErrors.PendingMigrations);
            }

            var changeTracking = new ChangeTrackingReader(context);

            if (!await changeTracking.IsEnabledAsync(cancellationToken))
            {
                return Result.Failure(SynchronizationErrors.ChangeTrackingDisabled);
            }

            return Result.Success();
        }
        catch (DbException)
        {
            return Result.Failure(SynchronizationErrors.DatabaseUnavailable);
        }
    }
}
