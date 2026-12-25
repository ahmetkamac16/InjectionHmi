using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Alarms;

/// <summary>
/// Alarm olaylarını ve operatör işlemlerini oluştukları anda kalıcı hale getirir.
/// </summary>
public interface IAlarmEventStore
{
    /// <returns>Oluşturulan alarm olayının Id'si.</returns>
    Task<long> RaiseAsync(
        int alarmDefinitionId,
        double valueAtRaise,
        DateTime raisedAtUtc,
        CancellationToken cancellationToken);

    Task<Result> AcknowledgeAsync(
        long alarmEventId,
        string acknowledgedBy,
        DateTime acknowledgedAtUtc,
        CancellationToken cancellationToken);

    Task<Result> ClearAsync(long alarmEventId, DateTime clearedAtUtc, CancellationToken cancellationToken);
}
