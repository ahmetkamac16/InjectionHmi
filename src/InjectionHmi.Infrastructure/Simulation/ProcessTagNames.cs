namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Simülatörün yazdığı tag adları. Ana veri (Persistence/Seed/MasterData.cs) ile aynı olmalıdır;
/// bir ad eksikse simülatör açılırken hata verir.
/// </summary>
internal static class ProcessTagNames
{
    public const string CycleTime = "CycleTime";
    public const string Cushion = "Cushion";
    public const string InjectionPressurePeak = "InjectionPressurePeak";
    public const string MeltTemperature = "MeltTemperature";
    public const string MoldTemperature = "MoldTemperature";
    public const string HydraulicOilTemp = "HydraulicOilTemp";
    public const string ClampForce = "ClampForce";
    public const string MachineState = "MachineState";
    public const string GoodCount = "GoodCount";
    public const string ScrapCount = "ScrapCount";
    public const string DryerDewPoint = "DewPoint";

    public static IReadOnlyList<string> MachineTags { get; } =
    [
        CycleTime,
        Cushion,
        InjectionPressurePeak,
        MeltTemperature,
        MoldTemperature,
        HydraulicOilTemp,
        ClampForce,
        MachineState,
        GoodCount,
        ScrapCount,
    ];
}
