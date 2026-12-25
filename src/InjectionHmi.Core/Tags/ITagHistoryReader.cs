namespace InjectionHmi.Core.Tags;

/// <summary>
/// Trend ekranları için tag geçmişini okur. Anlık değerler eşzamanlama döngüsünden gelir;
/// bu arayüz yalnızca geçmiş (trend) verisi içindir.
/// </summary>
public interface ITagHistoryReader
{
    /// <summary>
    /// Verilen aralıktaki geçmiş değerleri zaman sırasıyla döndürür. Geçmiş yalnızca değer
    /// deadband'i aştığında yazıldığı için, aralığın başında hangi değerde olunduğu bilinsin
    /// diye aralıktan önceki son değer de (varsa) listenin başına eklenir.
    /// </summary>
    Task<IReadOnlyDictionary<int, IReadOnlyList<TagValue>>> GetHistoryAsync(
        IReadOnlyCollection<int> tagIds,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken);
}
