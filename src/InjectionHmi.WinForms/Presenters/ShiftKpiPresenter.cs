using InjectionHmi.Core.Kpi;

namespace InjectionHmi.WinForms.Presenters;

/// <summary>
/// Vardiya OEE raporunu yükler. Ekranlar raporu belirli aralıklarla yeniler.
/// </summary>
internal sealed class ShiftKpiPresenter(IShiftKpiReader kpiReader)
{
    public const int RefreshIntervalMilliseconds = 10_000;

    /// <param name="shiftOffset">0: şu anki vardiya, -1: bir önceki…</param>
    public Task<ShiftKpiReport> LoadAsync(int shiftOffset, CancellationToken cancellationToken) =>
        kpiReader.GetReportAsync(shiftOffset, cancellationToken);
}
