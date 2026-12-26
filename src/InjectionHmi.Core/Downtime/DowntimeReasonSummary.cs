namespace InjectionHmi.Core.Downtime;

/// <summary>
/// Operatör ekranında seçilebilecek duruş sebebi.
/// </summary>
public sealed record DowntimeReasonSummary(int Id, string Code, string Name, DowntimeCategory Category)
{
    public bool IsPlanned => Category == DowntimeCategory.Planned;
}
