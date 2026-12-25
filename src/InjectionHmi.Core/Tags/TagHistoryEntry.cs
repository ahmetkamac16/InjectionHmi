namespace InjectionHmi.Core.Tags;

/// <summary>
/// Bir tag'in geçmiş değeri. Yalnızca eklenir, güncellenmez.
/// </summary>
public sealed class TagHistoryEntry
{
    // EF Core için
    private TagHistoryEntry()
    {
    }

    public long Id { get; private set; }

    public int TagId { get; private set; }

    public double Value { get; private set; }

    public DataQuality Quality { get; private set; }

    public DateTime SourceTimestamp { get; private set; }

    public static TagHistoryEntry Create(int tagId, TagValue value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tagId);

        return new TagHistoryEntry
        {
            TagId = tagId,
            Value = value.Value,
            Quality = value.Quality,
            SourceTimestamp = value.SourceTimestamp,
        };
    }
}
