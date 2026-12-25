using InjectionHmi.Core.Tags;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence.Writers;

/// <summary>
/// Tag değerlerini tek bir SaveChanges (tek transaction) ile yazar.
/// Geçmişe yazma kararı, son anlık değere göre değil son yazılan geçmiş değerine göre verilir;
/// böylece deadband'den küçük adımlarla yavaşça kayan bir değer de geçmişte görünür.
/// </summary>
internal sealed class TagValueWriter(IDbContextFactory<HmiDbContext> contextFactory) : ITagValueWriter, IDisposable
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly Dictionary<int, TagValue> _lastRecordedValues = [];

    public async Task WriteAsync(IReadOnlyCollection<TagSample> samples, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(samples);

        if (samples.Count == 0)
        {
            return;
        }

        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await WriteCoreAsync(samples, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public void Dispose() => _writeLock.Dispose();

    private async Task WriteCoreAsync(IReadOnlyCollection<TagSample> samples, CancellationToken cancellationToken)
    {
        int[] tagIds = samples.Select(sample => sample.TagId).Distinct().ToArray();

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        Dictionary<int, Tag> tags = await context.Tags
            .AsNoTracking()
            .Where(tag => tagIds.Contains(tag.Id))
            .ToDictionaryAsync(tag => tag.Id, cancellationToken);

        Dictionary<int, TagCurrentValue> currentValues = await context.TagCurrentValues
            .Where(value => tagIds.Contains(value.TagId))
            .ToDictionaryAsync(value => value.TagId, cancellationToken);

        await LoadLastRecordedValuesAsync(context, tagIds, cancellationToken);

        var recordedInThisBatch = new Dictionary<int, TagValue>();

        foreach (TagSample sample in samples)
        {
            if (!tags.TryGetValue(sample.TagId, out Tag? tag))
            {
                throw new InvalidOperationException($"Tag {sample.TagId} does not exist.");
            }

            if (!ApplyCurrentValue(context, currentValues, sample))
            {
                // Eldeki değerden daha eski bir değer; yok sayılır.
                continue;
            }

            TagValue? lastRecorded = GetLastRecordedValue(sample.TagId, recordedInThisBatch);

            if (tag.ShouldRecordHistory(lastRecorded, sample.Value))
            {
                context.TagHistory.Add(TagHistoryEntry.Create(sample.TagId, sample.Value));
                recordedInThisBatch[sample.TagId] = sample.Value;
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        // Önbellek yalnızca kayıt başarılı olduktan sonra güncellenir.
        foreach ((int tagId, TagValue value) in recordedInThisBatch)
        {
            _lastRecordedValues[tagId] = value;
        }
    }

    private static bool ApplyCurrentValue(
        HmiDbContext context,
        Dictionary<int, TagCurrentValue> currentValues,
        TagSample sample)
    {
        if (currentValues.TryGetValue(sample.TagId, out TagCurrentValue? currentValue))
        {
            return currentValue.Apply(sample.Value);
        }

        TagCurrentValue created = TagCurrentValue.Create(sample.TagId, sample.Value);
        context.TagCurrentValues.Add(created);
        currentValues[sample.TagId] = created;
        return true;
    }

    private TagValue? GetLastRecordedValue(int tagId, Dictionary<int, TagValue> recordedInThisBatch)
    {
        if (recordedInThisBatch.TryGetValue(tagId, out TagValue pendingValue))
        {
            return pendingValue;
        }

        if (_lastRecordedValues.TryGetValue(tagId, out TagValue storedValue))
        {
            return storedValue;
        }

        return null;
    }

    private async Task LoadLastRecordedValuesAsync(
        HmiDbContext context,
        int[] tagIds,
        CancellationToken cancellationToken)
    {
        int[] missingTagIds = tagIds.Where(tagId => !_lastRecordedValues.ContainsKey(tagId)).ToArray();

        if (missingTagIds.Length == 0)
        {
            return;
        }

        List<TagHistoryEntry> lastEntries = await context.TagHistory
            .AsNoTracking()
            .Where(entry => missingTagIds.Contains(entry.TagId))
            .GroupBy(entry => entry.TagId)
            .Select(group => group.OrderByDescending(entry => entry.SourceTimestamp).First())
            .ToListAsync(cancellationToken);

        foreach (TagHistoryEntry entry in lastEntries)
        {
            _lastRecordedValues[entry.TagId] = new TagValue(entry.Value, entry.SourceTimestamp, entry.Quality);
        }
    }
}
