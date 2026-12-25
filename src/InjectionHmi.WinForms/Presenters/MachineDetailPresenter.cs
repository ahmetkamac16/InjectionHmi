using InjectionHmi.Core.Common;
using InjectionHmi.Core.Tags;

namespace InjectionHmi.WinForms.Presenters;

/// <summary>
/// Makine detay ekranının trend verisi.
/// </summary>
internal sealed class MachineDetailPresenter(ITagHistoryReader historyReader, IClock clock)
{
    public static readonly TimeSpan TrendWindow = TimeSpan.FromMinutes(30);

    public DateTime UtcNow => clock.UtcNow;

    public Task<IReadOnlyDictionary<int, IReadOnlyList<TagValue>>> LoadTrendsAsync(
        IReadOnlyCollection<int> tagIds,
        CancellationToken cancellationToken)
    {
        DateTime nowUtc = clock.UtcNow;
        return historyReader.GetHistoryAsync(tagIds, nowUtc - TrendWindow, nowUtc, cancellationToken);
    }
}
