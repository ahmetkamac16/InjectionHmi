namespace InjectionHmi.Core.Synchronization;

public static class AlarmUrgency
{
    /// <summary>
    /// Alarmları operatörün ilgilenmesi gereken sıraya dizer: önce onaylanmamışlar,
    /// sonra hâlâ aktif olanlar, sonra yüksek öncelikliler, en son da en yeniler.
    /// </summary>
    public static IReadOnlyList<AlarmSnapshot> OrderByUrgency(this IEnumerable<AlarmSnapshot> alarms)
    {
        ArgumentNullException.ThrowIfNull(alarms);

        return alarms
            .OrderByDescending(alarm => alarm.IsUnacknowledged)
            .ThenByDescending(alarm => alarm.IsActive)
            .ThenByDescending(alarm => alarm.Priority)
            .ThenByDescending(alarm => alarm.RaisedAt)
            .ToArray();
    }
}
