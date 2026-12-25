using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Common;
using InjectionHmi.WinForms.Hosting;

namespace InjectionHmi.WinForms.Presenters;

/// <summary>
/// Operatörün alarm onaylarını veritabanına yazar. Ekran, onayın sonucunu bir sonraki
/// eşzamanlama turunda veritabanından okuyarak görür.
/// </summary>
internal sealed class AlarmAcknowledgementPresenter(
    IAlarmEventStore alarmEventStore,
    IClock clock,
    OperatorSession operatorSession)
{
    /// <returns>Onaylanan alarm sayısı. Zaten onaylanmış alarmlar sayılmaz.</returns>
    public async Task<int> AcknowledgeAsync(IReadOnlyCollection<long> alarmEventIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(alarmEventIds);

        int acknowledgedCount = 0;

        foreach (long alarmEventId in alarmEventIds)
        {
            Result result = await alarmEventStore.AcknowledgeAsync(
                alarmEventId,
                operatorSession.OperatorName,
                clock.UtcNow,
                cancellationToken);

            if (result.IsSuccess)
            {
                acknowledgedCount++;
            }
        }

        return acknowledgedCount;
    }
}
