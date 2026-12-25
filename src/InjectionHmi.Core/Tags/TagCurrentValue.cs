namespace InjectionHmi.Core.Tags;

/// <summary>
/// Bir tag'in anlık değeri. Her tag için tek satır tutulur ve güncellenir;
/// ekranlar anlık değerleri buradan okur.
/// </summary>
public sealed class TagCurrentValue
{
    // EF Core için
    private TagCurrentValue()
    {
    }

    public int TagId { get; private set; }

    public double Value { get; private set; }

    public DataQuality Quality { get; private set; }

    public DateTime SourceTimestamp { get; private set; }

    public static TagCurrentValue Create(int tagId, TagValue value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tagId);

        return new TagCurrentValue
        {
            TagId = tagId,
            Value = value.Value,
            Quality = value.Quality,
            SourceTimestamp = value.SourceTimestamp,
        };
    }

    /// <summary>
    /// Yeni değeri uygular. Mevcut değerden daha eski zaman damgalı değerler reddedilir.
    /// </summary>
    /// <returns>Değer uygulandıysa true.</returns>
    public bool Apply(TagValue value)
    {
        if (value.SourceTimestamp < SourceTimestamp)
        {
            return false;
        }

        Value = value.Value;
        Quality = value.Quality;
        SourceTimestamp = value.SourceTimestamp;
        return true;
    }

    public TagValue ToTagValue() => new(Value, SourceTimestamp, Quality);
}
