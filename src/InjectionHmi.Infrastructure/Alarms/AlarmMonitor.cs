using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Common;
using InjectionHmi.Core.Synchronization;
using Microsoft.Extensions.Logging;

namespace InjectionHmi.Infrastructure.Alarms;

/// <summary>
/// Alarm motoru. Her turda veritabanından okunmuş anlık görüntüyü değerlendirir ve
/// sonucu (yeni alarm, temizlenen alarm) veritabanına yazar. Ekranlar alarmları
/// bir sonraki eşzamanlama turunda veritabanından okuyarak görür.
/// </summary>
internal sealed class AlarmMonitor(
    IHmiStateStore stateStore,
    IAlarmEventStore alarmEventStore,
    IClock clock,
    AlarmMonitorOptions options,
    ILogger<AlarmMonitor> logger) : IAlarmMonitor
{
    private readonly AlarmEvaluator _evaluator = new();

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TimeSpan delay = options.EvaluationInterval;

            try
            {
                await EvaluateOnceAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Alarm evaluation failed. Retrying in {RetryInterval}.",
                    options.RetryInterval);

                delay = options.RetryInterval;
            }

            try
            {
                await Task.Delay(delay, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Tek bir değerlendirme turu. Testler tarafından da doğrudan çağrılır.
    /// </summary>
    internal async Task EvaluateOnceAsync(CancellationToken cancellationToken)
    {
        HmiSnapshot snapshot = stateStore.Current;

        // Bağlantı yokken değerler güvenilir değildir; karar verilmez.
        if (snapshot.Connection != ConnectionStatus.Connected)
        {
            return;
        }

        DateTime nowUtc = clock.UtcNow;

        foreach (AlarmAction action in _evaluator.Evaluate(snapshot, nowUtc))
        {
            if (action.Kind == AlarmActionKind.Raise)
            {
                await alarmEventStore.RaiseAsync(action.DefinitionId, action.Value, nowUtc, cancellationToken);
                continue;
            }

            // Eşzamanlama henüz yansıtmadıysa alarm zaten temizlenmiş olabilir; bu bir hata değildir.
            await alarmEventStore.ClearAsync(action.EventId!.Value, nowUtc, cancellationToken);
        }
    }
}
