using InjectionHmi.Core.Downtime;

namespace InjectionHmi.Core.Tests.Downtime;

public sealed class PlannedDowntimeCalculatorTests
{
    private const int BreakReasonId = 1;
    private const int BreakdownReasonId = 4;

    private static readonly DateTime _windowStart = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime _windowEnd = _windowStart.AddHours(2);
    private static readonly HashSet<int> _plannedReasonIds = [BreakReasonId];

    [Fact]
    public void GetPlannedDowntime_CountsOnlyPlannedReasonsInsideWindow()
    {
        DowntimeEvent[] events =
        [
            // Pencereden önce başlayan mola: yalnızca 10 dakikası pencerede.
            Downtime(_windowStart.AddMinutes(-20), _windowStart.AddMinutes(10), BreakReasonId),
            Downtime(_windowStart.AddMinutes(30), _windowStart.AddMinutes(45), BreakdownReasonId),
            Downtime(_windowStart.AddMinutes(50), _windowStart.AddMinutes(60), reasonId: null),
        ];

        TimeSpan planned = PlannedDowntimeCalculator.GetPlannedDowntime(events, _plannedReasonIds, _windowStart, _windowEnd);

        Assert.Equal(TimeSpan.FromMinutes(10), planned);
    }

    [Fact]
    public void GetPlannedDowntime_OpenEvent_LastsUntilWindowEnd()
    {
        DowntimeEvent[] events = [Downtime(_windowEnd.AddMinutes(-15), endedAt: null, BreakReasonId)];

        TimeSpan planned = PlannedDowntimeCalculator.GetPlannedDowntime(events, _plannedReasonIds, _windowStart, _windowEnd);

        Assert.Equal(TimeSpan.FromMinutes(15), planned);
    }

    private static DowntimeEvent Downtime(DateTime startedAt, DateTime? endedAt, int? reasonId)
    {
        DowntimeEvent downtime = DowntimeEvent.Start(1, startedAt);

        if (endedAt is { } end)
        {
            downtime.End(end);
        }

        if (reasonId is { } id)
        {
            downtime.AssignReason(id, "Operator01", startedAt);
        }

        return downtime;
    }
}
