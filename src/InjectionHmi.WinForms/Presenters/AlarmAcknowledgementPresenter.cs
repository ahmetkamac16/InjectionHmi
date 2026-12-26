using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Common;
using InjectionHmi.Core.Users;
using InjectionHmi.WinForms.Hosting;

namespace InjectionHmi.WinForms.Presenters;

/// <summary>
/// Giriş yapmış kullanıcının alarm onaylarını veritabanına yazar. Ekran, onayın sonucunu bir
/// sonraki eşzamanlama turunda veritabanından okuyarak görür.
/// </summary>
internal sealed class AlarmAcknowledgementPresenter(
    IAlarmEventStore alarmEventStore,
    IClock clock,
    UserSessionContext sessionContext)
{
    /// <returns>Onaylanan alarm sayısı. Zaten onaylanmış alarmlar sayılmaz.</returns>
    public async Task<int> AcknowledgeAsync(IReadOnlyCollection<long> alarmEventIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(alarmEventIds);

        if (!sessionContext.Has(Permission.AcknowledgeAlarms))
        {
            return 0;
        }

        int acknowledgedCount = 0;

        foreach (long alarmEventId in alarmEventIds)
        {
            Result result = await alarmEventStore.AcknowledgeAsync(
                alarmEventId,
                sessionContext.UserName,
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
