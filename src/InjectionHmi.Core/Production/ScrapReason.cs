namespace InjectionHmi.Core.Production;

/// <summary>
/// Hurda nedeni. Arayüzde Türkçe karşılıklarıyla gösterilir.
/// </summary>
public enum ScrapReason
{
    None = 0,

    /// <summary>Eksik baskı (genellikle düşük yastık / yetersiz malzeme).</summary>
    ShortShot = 1,

    /// <summary>Çapak (yüksek basınç / kalıp sıcaklığı).</summary>
    Flash = 2,

    /// <summary>Çökme izi (yetersiz ütüleme / kalıp sıcaklığı).</summary>
    SinkMark = 3,

    /// <summary>Gümüş çizgi (nemli malzeme).</summary>
    Splay = 4,

    Other = 99,
}
