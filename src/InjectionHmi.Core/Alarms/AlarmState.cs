namespace InjectionHmi.Core.Alarms;

/// <summary>
/// ISA-18.2 alarm durumları.
/// </summary>
public enum AlarmState
{
    /// <summary>Koşul sürüyor, operatör henüz onaylamadı.</summary>
    ActiveUnacknowledged = 1,

    /// <summary>Koşul sürüyor, operatör onayladı.</summary>
    ActiveAcknowledged = 2,

    /// <summary>Koşul geçti ama operatör onaylamadı; listede kalır.</summary>
    ClearedUnacknowledged = 3,

    /// <summary>Koşul geçti ve onaylandı; alarm kapandı.</summary>
    Closed = 4,
}
