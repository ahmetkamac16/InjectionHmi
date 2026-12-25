namespace InjectionHmi.Core.Shifts;

/// <summary>
/// Bir vardiyanın belirli bir gündeki gerçekleşmesi, örn. "26.12.2026 1. Vardiya".
/// UTC zamanlar hesaplar içindir; yerel zamanlar ekranda gösterim içindir.
/// </summary>
public sealed record ShiftPeriod(
    Shift Shift,
    DateOnly ProductionDate,
    DateTime StartUtc,
    DateTime EndUtc,
    DateTime StartLocal,
    DateTime EndLocal)
{
    public bool Contains(DateTime utc) => utc >= StartUtc && utc < EndUtc;

    /// <summary>Vardiyanın şu ana kadar geçen kısmı (vardiya bittiyse tamamı).</summary>
    public DateTime GetElapsedEndUtc(DateTime nowUtc) => nowUtc < EndUtc ? nowUtc : EndUtc;
}
