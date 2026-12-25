namespace InjectionHmi.Core.Tags;

/// <summary>
/// Hattaki standart tag adları. Ana veri, simülatör ve ekranlar bu adları kullanır.
/// </summary>
public static class LineTagNames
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
}
