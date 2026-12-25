using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Downtime;

public interface IDowntimeService
{
    /// <summary>Duruşa sebep atar (operatör girişi).</summary>
    Task<Result> AssignReasonAsync(
        long downtimeEventId,
        int reasonId,
        string assignedBy,
        CancellationToken cancellationToken);
}
