namespace InjectionHmi.Core.Alarms;

public enum AlarmCondition
{
    /// <summary>Değer eşiğin üzerinde.</summary>
    AboveThreshold = 1,

    /// <summary>Değer eşiğin altında.</summary>
    BelowThreshold = 2,

    /// <summary>Değerin tag hedefinden mutlak sapması eşiğin üzerinde.</summary>
    DeviationFromTarget = 3,
}
