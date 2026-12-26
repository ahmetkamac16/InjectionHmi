using InjectionHmi.Core.Downtime;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence.Readers;

internal sealed class DowntimeReasonReader(IDbContextFactory<HmiDbContext> contextFactory) : IDowntimeReasonReader
{
    public async Task<IReadOnlyList<DowntimeReasonSummary>> GetReasonsAsync(CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.DowntimeReasons
            .AsNoTracking()
            .OrderBy(reason => reason.Id)
            .Select(reason => new DowntimeReasonSummary(reason.Id, reason.Code, reason.Name, reason.Category))
            .ToListAsync(cancellationToken);
    }
}
