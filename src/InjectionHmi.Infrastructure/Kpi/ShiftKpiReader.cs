using InjectionHmi.Core.Common;
using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Shifts;
using InjectionHmi.Infrastructure.Configuration;
using InjectionHmi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Kpi;

/// <summary>
/// Vardiya OEE'sini veritabanındaki durum kayıtlarından ve çevrimlerden hesaplar.
/// Planlı süre, vardiyanın geçen kısmından planlı sebepli duruşların (mola, planlı bakım,
/// kalıp değişimi) düşülmesiyle bulunur.
/// </summary>
internal sealed class ShiftKpiReader(
    IDbContextFactory<HmiDbContext> contextFactory,
    IClock clock,
    PlantOptions plantOptions) : IShiftKpiReader
{
    public async Task<ShiftKpiReport> GetReportAsync(int shiftOffset, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(shiftOffset, 0);

        DateTime nowUtc = clock.UtcNow;

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        List<Shift> shifts = await context.Shifts.AsNoTracking().ToListAsync(cancellationToken);
        ShiftPeriod period = FindPeriod(new ShiftCalendar(shifts, plantOptions.TimeZone), nowUtc, shiftOffset);

        DateTime windowStart = period.StartUtc;
        DateTime windowEnd = period.GetElapsedEndUtc(nowUtc);

        List<Machine> machines = await context.Machines
            .AsNoTracking()
            .OrderBy(machine => machine.Id)
            .ToListAsync(cancellationToken);

        List<MachineStateLog> stateLogs = await context.MachineStateLogs
            .AsNoTracking()
            .Where(log => log.StartedAt < windowEnd && (log.EndedAt == null || log.EndedAt > windowStart))
            .ToListAsync(cancellationToken);

        List<DowntimeEvent> downtimes = await context.DowntimeEvents
            .AsNoTracking()
            .Where(downtime => downtime.ReasonId != null
                && downtime.StartedAt < windowEnd
                && (downtime.EndedAt == null || downtime.EndedAt > windowStart))
            .ToListAsync(cancellationToken);

        HashSet<int> plannedReasonIds = (await context.DowntimeReasons
                .AsNoTracking()
                .Where(reason => reason.Category == DowntimeCategory.Planned)
                .Select(reason => reason.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var cycleCounts = await context.ProductionCycles
            .AsNoTracking()
            .Where(cycle => cycle.CycleEnd >= windowStart && cycle.CycleEnd < windowEnd)
            .GroupBy(cycle => cycle.MachineId)
            .Select(group => new
            {
                MachineId = group.Key,
                Total = group.Count(),
                Scrap = group.Count(cycle => cycle.IsScrap),
            })
            .ToDictionaryAsync(counts => counts.MachineId, cancellationToken);

        // Operatörün elle girdiği hurda: makinenin iyi saydığı parçalardır; toplam değişmez, hurda artar.
        Dictionary<int, int> manualScrap = await context.ManualScrapEntries
            .AsNoTracking()
            .Where(entry => entry.RecordedAt >= windowStart && entry.RecordedAt < windowEnd)
            .GroupBy(entry => entry.MachineId)
            .Select(group => new { MachineId = group.Key, Quantity = group.Sum(entry => entry.Quantity) })
            .ToDictionaryAsync(item => item.MachineId, item => item.Quantity, cancellationToken);

        TimeSpan elapsedTime = windowEnd > windowStart ? windowEnd - windowStart : TimeSpan.Zero;
        var inputs = new List<(int MachineId, OeeInput Input)>();

        foreach (Machine machine in machines)
        {
            TimeSpan runTime = RunTimeCalculator.GetRunTime(
                stateLogs.Where(log => log.MachineId == machine.Id),
                windowStart,
                windowEnd);

            TimeSpan plannedDowntime = PlannedDowntimeCalculator.GetPlannedDowntime(
                downtimes.Where(downtime => downtime.MachineId == machine.Id),
                plannedReasonIds,
                windowStart,
                windowEnd);

            TimeSpan plannedTime = elapsedTime - plannedDowntime;

            int total = cycleCounts.TryGetValue(machine.Id, out var counts) ? counts.Total : 0;
            int scrap = Math.Min(total, (counts?.Scrap ?? 0) + manualScrap.GetValueOrDefault(machine.Id));

            inputs.Add((machine.Id, new OeeInput(plannedTime, runTime, machine.IdealCycleTimeSeconds, total, scrap)));
        }

        MachineKpi[] machineKpis = inputs
            .Select(item => new MachineKpi(item.MachineId, OeeCalculator.Calculate(item.Input)))
            .ToArray();

        OeeResult line = inputs.Count == 0
            ? OeeResult.Empty
            : OeeCalculator.Combine(inputs.Select(item => item.Input));

        return new ShiftKpiReport(period, nowUtc, machineKpis, line);
    }

    private static ShiftPeriod FindPeriod(ShiftCalendar calendar, DateTime nowUtc, int shiftOffset)
    {
        ShiftPeriod period = calendar.GetShiftAt(nowUtc)
            ?? throw new InvalidOperationException("No shift is defined for the current time.");

        for (int step = 0; step > shiftOffset; step--)
        {
            period = calendar.GetPrevious(period)
                ?? throw new InvalidOperationException("No shift is defined before the requested shift.");
        }

        return period;
    }
}
