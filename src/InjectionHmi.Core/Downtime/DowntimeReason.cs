namespace InjectionHmi.Core.Downtime;

/// <summary>
/// Duruş sebebi tanımı. Operatör duruşa bu listeden bir sebep atar.
/// </summary>
public sealed class DowntimeReason
{
    // EF Core için
    private DowntimeReason()
    {
    }

    public int Id { get; private set; }

    /// <summary>Sebep kodu, örn. "MoldChange".</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public DowntimeCategory Category { get; private set; }

    public bool IsPlanned => Category == DowntimeCategory.Planned;

    public static DowntimeReason Create(string code, string name, DowntimeCategory category)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(nameof(category));
        }

        return new DowntimeReason
        {
            Code = code,
            Name = name,
            Category = category,
        };
    }
}
