namespace InjectionHmi.Core.Kpi;

/// <summary>
/// Vardiya OEE raporunu veritabanındaki çevrim ve durum kayıtlarından hesaplar.
/// </summary>
public interface IShiftKpiReader
{
    /// <param name="shiftOffset">0: şu anki vardiya, -1: bir önceki, -2: ondan önceki…</param>
    Task<ShiftKpiReport> GetReportAsync(int shiftOffset, CancellationToken cancellationToken);
}
