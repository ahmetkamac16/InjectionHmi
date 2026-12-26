namespace InjectionHmi.Core.Downtime;

public interface IDowntimeReasonReader
{
    Task<IReadOnlyList<DowntimeReasonSummary>> GetReasonsAsync(CancellationToken cancellationToken);
}
