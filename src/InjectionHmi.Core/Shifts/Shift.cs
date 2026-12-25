namespace InjectionHmi.Core.Shifts;

/// <summary>
/// Vardiya tanımı. Saatler tesisin yerel saatiyle tutulur; bitiş saati başlangıçtan
/// küçük ya da eşitse (örn. 16:00–00:00) vardiya ertesi güne taşar.
/// </summary>
public sealed class Shift
{
    // EF Core için
    private Shift()
    {
    }

    public int Id { get; private set; }

    /// <summary>Vardiya kodu, örn. "V1".</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }

    public bool CrossesMidnight => EndTime <= StartTime;

    public TimeSpan Duration => CrossesMidnight
        ? TimeSpan.FromDays(1) - (StartTime - EndTime)
        : EndTime - StartTime;

    public static Shift Create(string code, string name, TimeOnly startTime, TimeOnly endTime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new Shift
        {
            Code = code,
            Name = name,
            StartTime = startTime,
            EndTime = endTime,
        };
    }
}
