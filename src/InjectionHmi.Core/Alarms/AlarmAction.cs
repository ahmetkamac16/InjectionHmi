namespace InjectionHmi.Core.Alarms;

/// <summary>
/// Alarm değerlendirmesinin sonucu: yeni bir alarm oluştur ya da aktif bir alarmı temizle.
/// </summary>
public sealed record AlarmAction(AlarmActionKind Kind, int DefinitionId, long? EventId, double Value)
{
    public static AlarmAction Raise(int definitionId, double value) =>
        new(AlarmActionKind.Raise, definitionId, EventId: null, value);

    public static AlarmAction Clear(int definitionId, long eventId, double value) =>
        new(AlarmActionKind.Clear, definitionId, eventId, value);
}
