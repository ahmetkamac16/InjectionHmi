using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Production;

public interface IScrapEntryService
{
    /// <summary>
    /// Operatörün elle girdiği hurdayı kaydeder. Makinede aktif iş emri varsa giriş ona bağlanır
    /// ve o kadar iyi parça hurdaya çevrilir.
    /// </summary>
    Task<Result> RecordAsync(
        int machineId,
        ScrapReason reason,
        int quantity,
        string recordedBy,
        CancellationToken cancellationToken);
}
