using InjectionHmi.Core.Tags;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence.Readers;

internal sealed class TagHistoryReader(IDbContextFactory<HmiDbContext> contextFactory) : ITagHistoryReader
{
    public async Task<IReadOnlyDictionary<int, IReadOnlyList<TagValue>>> GetHistoryAsync(
        IReadOnlyCollection<int> tagIds,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tagIds);

        int[] ids = tagIds.Distinct().ToArray();

        if (ids.Length == 0)
        {
            return new Dictionary<int, IReadOnlyList<TagValue>>();
        }

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        List<TagHistoryEntry> entriesInRange = await context.TagHistory
            .AsNoTracking()
            .Where(entry => ids.Contains(entry.TagId)
                && entry.SourceTimestamp >= fromUtc
                && entry.SourceTimestamp <= toUtc)
            .OrderBy(entry => entry.SourceTimestamp)
            .ToListAsync(cancellationToken);

        List<TagHistoryEntry> entriesBeforeRange = await context.TagHistory
            .AsNoTracking()
            .Where(entry => ids.Contains(entry.TagId) && entry.SourceTimestamp < fromUtc)
            .GroupBy(entry => entry.TagId)
            .Select(group => group.OrderByDescending(entry => entry.SourceTimestamp).First())
            .ToListAsync(cancellationToken);

        return ids.ToDictionary(
            tagId => tagId,
            tagId => (IReadOnlyList<TagValue>)entriesBeforeRange
                .Where(entry => entry.TagId == tagId)
                .Concat(entriesInRange.Where(entry => entry.TagId == tagId))
                .Select(entry => new TagValue(entry.Value, entry.SourceTimestamp, entry.Quality))
                .ToArray());
    }
}
