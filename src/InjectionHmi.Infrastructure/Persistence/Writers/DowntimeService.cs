using InjectionHmi.Core.Common;
using InjectionHmi.Core.Downtime;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence.Writers;

internal sealed class DowntimeService(IDbContextFactory<HmiDbContext> contextFactory, IClock clock) : IDowntimeService
{
    public async Task<Result> AssignReasonAsync(
        long downtimeEventId,
        int reasonId,
        string assignedBy,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assignedBy);

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        DowntimeEvent? downtime = await context.DowntimeEvents
            .SingleOrDefaultAsync(candidate => candidate.Id == downtimeEventId, cancellationToken);

        if (downtime is null)
        {
            return Result.Failure(DowntimeErrors.NotFound);
        }

        if (!await context.DowntimeReasons.AnyAsync(reason => reason.Id == reasonId, cancellationToken))
        {
            return Result.Failure(DowntimeErrors.ReasonNotFound);
        }

        downtime.AssignReason(reasonId, assignedBy, clock.UtcNow);
        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
