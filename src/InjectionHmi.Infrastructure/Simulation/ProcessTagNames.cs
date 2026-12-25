using InjectionHmi.Core.Tags;

namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Simülatörün her makinede yazdığı tag'ler. Adlar Core'daki LineTagNames'ten gelir ve
/// ana veriyle (Persistence/Seed/MasterData.cs) aynı olmalıdır; bir ad eksikse simülatör
/// açılırken hata verir.
/// </summary>
internal static class ProcessTagNames
{
    public const string CycleTime = LineTagNames.CycleTime;
    public const string Cushion = LineTagNames.Cushion;
    public const string InjectionPressurePeak = LineTagNames.InjectionPressurePeak;
    public const string MeltTemperature = LineTagNames.MeltTemperature;
    public const string MoldTemperature = LineTagNames.MoldTemperature;
    public const string HydraulicOilTemp = LineTagNames.HydraulicOilTemp;
    public const string ClampForce = LineTagNames.ClampForce;
    public const string MachineState = LineTagNames.MachineState;
    public const string GoodCount = LineTagNames.GoodCount;
    public const string ScrapCount = LineTagNames.ScrapCount;
    public const string DryerDewPoint = LineTagNames.DryerDewPoint;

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
