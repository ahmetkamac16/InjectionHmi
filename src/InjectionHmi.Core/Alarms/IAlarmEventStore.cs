using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Alarms;

/// <summary>
/// Alarm olaylarını ve operatör işlemlerini oluştukları anda kalıcı hale getirir.
/// </summary>
public interface IAlarmEventStore
{
    /// <summary>
    /// Yeni bir alarm olayı oluşturur. Aynı tanım için zaten aktif bir olay varsa yenisi
    /// oluşturulmaz; böylece bir tanım için aynı anda yalnızca bir aktif alarm olur.
    /// </summary>
    /// <returns>Oluşturulan (ya da zaten aktif olan) alarm olayının Id'si.</returns>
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
