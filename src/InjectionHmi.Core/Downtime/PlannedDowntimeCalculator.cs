namespace InjectionHmi.Core.Downtime;

public static class PlannedDowntimeCalculator
{
    /// <summary>
    /// Planlı sebep atanmış duruşların verilen zaman aralığına düşen toplam süresi.
    /// Açık duruş aralığın sonuna kadar sürmüş kabul edilir.
    /// </summary>
    public static TimeSpan GetPlannedDowntime(
        IEnumerable<DowntimeEvent> events,
        IReadOnlySet<int> plannedReasonIds,
        DateTime windowStartUtc,
        DateTime windowEndUtc)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(plannedReasonIds);

        if (windowEndUtc <= windowStartUtc)
        {
            return TimeSpan.Zero;
        }

        long plannedTicks = 0;

        foreach (DowntimeEvent downtime in events)
        {
            if (downtime.ReasonId is not { } reasonId || !plannedReasonIds.Contains(reasonId))
            {
                continue;
            }

            DateTime start = downtime.StartedAt > windowStartUtc ? downtime.StartedAt : windowStartUtc;
            DateTime eventEnd = downtime.EndedAt ?? windowEndUtc;
            DateTime end = eventEnd < windowEndUtc ? eventEnd : windowEndUtc;

            if (end > start)
            {
                plannedTicks += (end - start).Ticks;
            }
        }

        return TimeSpan.FromTicks(plannedTicks);
    }
}
