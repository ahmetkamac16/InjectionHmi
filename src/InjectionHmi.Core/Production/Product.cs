namespace InjectionHmi.Core.Production;

/// <summary>
/// Üretilen parça tanımı. İş emirleri bir ürüne bağlıdır.
/// </summary>
public sealed class Product
{
    // EF Core için
    private Product()
    {
    }

    public int Id { get; private set; }

    /// <summary>Ürün kodu, örn. "P-1001".</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    /// <summary>Hammadde kısaltması, örn. "PP".</summary>
    public string Material { get; private set; } = string.Empty;

    public double IdealCycleTimeSeconds { get; private set; }

    /// <summary>Kalıptaki göz sayısı: bir çevrimde çıkan parça adedi.</summary>
    public int CavityCount { get; private set; }

    public static Product Create(string code, string name, string material, double idealCycleTimeSeconds, int cavityCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(material);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(idealCycleTimeSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cavityCount);

        return new Product
        {
            Code = code,
            Name = name,
            Material = material,
            IdealCycleTimeSeconds = idealCycleTimeSeconds,
            CavityCount = cavityCount,
        };
    }
}
