using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Alarms;

public static class AlarmErrors
{
    public static readonly Error AlreadyAcknowledged = new(
        "Alarm.AlreadyAcknowledged",
        "The alarm has already been acknowledged.");

    public static readonly Error AlreadyCleared = new(
        "Alarm.AlreadyCleared",
        "The alarm has already been cleared.");

    public static readonly Error NotFound = new(
        "Alarm.NotFound",
        "The alarm event does not exist.");
}
