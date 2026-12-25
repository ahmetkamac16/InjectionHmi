namespace InjectionHmi.Core.Tags;

/// <summary>
/// Bir proses değeri: değer + kaynaktaki zaman damgası (UTC) + kalite.
/// </summary>
public readonly record struct TagValue(double Value, DateTime SourceTimestamp, DataQuality Quality)
{
    public bool IsGood => Quality == DataQuality.Good;
}
