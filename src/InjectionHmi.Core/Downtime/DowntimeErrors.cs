using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Downtime;

public static class DowntimeErrors
{
    public static readonly Error NotFound = new(
        "Downtime.NotFound",
        "The downtime event does not exist.");

    public static readonly Error ReasonNotFound = new(
        "Downtime.ReasonNotFound",
        "The downtime reason does not exist.");
}
