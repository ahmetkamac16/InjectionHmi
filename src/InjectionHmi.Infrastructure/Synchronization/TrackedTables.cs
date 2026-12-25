namespace InjectionHmi.Infrastructure.Synchronization;

/// <summary>
/// Change Tracking ile izlenen tablolar (EnableChangeTracking migration'ı ile aynı liste).
/// Bu adlar SQL içine yazıldığı için yalnızca bu sabit liste kullanılır.
/// </summary>
internal static class TrackedTables
{
    public const string Machines = "Machines";
    public const string MachineStateLogs = "MachineStateLogs";
    public const string Tags = "Tags";
    public const string TagCurrentValues = "TagCurrentValues";
    public const string AlarmDefinitions = "AlarmDefinitions";
    public const string AlarmEvents = "AlarmEvents";
    public const string ProductionCycles = "ProductionCycles";

    public static IReadOnlySet<string> All { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        Machines,
        MachineStateLogs,
        Tags,
        TagCurrentValues,
        AlarmDefinitions,
        AlarmEvents,
        ProductionCycles,
    };
}
