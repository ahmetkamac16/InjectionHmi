using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Tags;
using InjectionHmi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Simülasyon ilk açıldığında son birkaç saatin verisini üretir: çevrimler, makine durumları
/// (ara sıra duruşlarla) ve son 30 dakikanın trend verisi. Böylece vardiya OEE'si ve trendler
/// uygulama açılır açılmaz dolu görünür. Aynı modeller kullanıldığı için canlı simülasyon
/// (sayaçlar, sıcaklıklar) üretilen verinin kaldığı yerden devam eder.
/// </summary>
internal sealed class HistoryBackfiller(
    IDbContextFactory<HmiDbContext> contextFactory,
    SimulationOptions options,
    ILogger<HistoryBackfiller> logger)
{
    private const double StepSeconds = 5;
    private const int TrendMinutes = 30;
    private const int TrendSampleIntervalSeconds = 10;
    private const double StopsPerMachinePerHour = 0.6;
    private const int MinimumStopMinutes = 5;
    private const int MaximumStopMinutes = 20;
    private const int RandomSeedOffset = 1000;

    private static readonly IReadOnlyDictionary<int, MachineFault> _noFaults = new Dictionary<int, MachineFault>();

    public async Task BackfillAsync(SimulatedLine line, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (options.BackfillHours <= 0)
        {
            return;
        }

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        Dictionary<int, Machine> machines = await context.Machines.ToDictionaryAsync(machine => machine.Id, cancellationToken);
        DateTime startUtc = GetStartUtc(nowUtc, machines.Values);

        if (await context.ProductionCycles.AnyAsync(cycle => cycle.CycleEnd >= startUtc, cancellationToken))
        {
            logger.LogInformation("Backfill skipped: production data already exists for the last {Hours} hours.", options.BackfillHours);
            return;
        }

        Dictionary<int, MachineStateLog> openLogs = await CloseOpenLogsAsync(context, startUtc, cancellationToken);

        var backfill = new BackfillRun(line, context, machines, openLogs, new Random(options.RandomSeed + RandomSeedOffset));
        backfill.Run(startUtc, nowUtc);

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Backfilled {Cycles} cycles and {HistoryEntries} history entries from {Start} to {End}.",
            backfill.CycleCount,
            backfill.HistoryEntryCount,
            startUtc,
            nowUtc);
    }

    /// <summary>
    /// Üretim, makinelerin son durum değişikliğinden önceye gidemez (durum geçmişi bozulmasın).
    /// </summary>
    private DateTime GetStartUtc(DateTime nowUtc, IEnumerable<Machine> machines)
    {
        DateTime startUtc = nowUtc.AddHours(-options.BackfillHours);
        DateTime latestStateChange = machines.Select(machine => machine.StateChangedAt).DefaultIfEmpty(startUtc).Max();
        return latestStateChange > startUtc ? latestStateChange : startUtc;
    }

    private static async Task<Dictionary<int, MachineStateLog>> CloseOpenLogsAsync(
        HmiDbContext context,
        DateTime startUtc,
        CancellationToken cancellationToken)
    {
        List<MachineStateLog> openLogs = await context.MachineStateLogs
            .Where(log => log.EndedAt == null)
            .ToListAsync(cancellationToken);

        foreach (MachineStateLog log in openLogs.Where(log => log.StartedAt <= startUtc))
        {
            log.Close(startUtc);
        }

        // Başlangıçtan sonra açılmış bir kayıt varsa (beklenmez) dokunulmaz; makine başına en fazla biri tutulur.
        return openLogs
            .Where(log => log.IsOpen)
            .GroupBy(log => log.MachineId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(log => log.StartedAt).First());
    }

    /// <summary>
    /// Tek bir geriye dönük üretim çalışması: modeli adım adım ilerletir ve kayıtları bağlama ekler.
    /// </summary>
    private sealed class BackfillRun(
        SimulatedLine line,
        HmiDbContext context,
        Dictionary<int, Machine> machines,
        Dictionary<int, MachineStateLog> openLogs,
        Random random)
    {
        private readonly Dictionary<int, DateTime> _stopEndsAt = [];

        public int CycleCount { get; private set; }

        public int HistoryEntryCount { get; private set; }

        public void Run(DateTime startUtc, DateTime endUtc)
        {
            DateTime trendStartUtc = endUtc.AddMinutes(-TrendMinutes);
            DateTime? lastTrendSampleUtc = null;
            bool isFirstStep = true;

            for (DateTime timestamp = startUtc.AddSeconds(StepSeconds); timestamp <= endUtc; timestamp = timestamp.AddSeconds(StepSeconds))
            {
                Dictionary<int, MachineState> requestedStates = isFirstStep
                    ? line.Machines.ToDictionary(machine => machine.MachineId, _ => MachineState.Running)
                    : PlanStops(timestamp);

                isFirstStep = false;

                LineTick tick = line.Advance(StepSeconds, timestamp, _noFaults, requestedStates, isDryerFaulty: false);

                ApplyStateChanges(tick.StateChanges, timestamp);
                AddCycles(tick.Cycles);

                if (timestamp >= trendStartUtc
                    && (lastTrendSampleUtc is null || (timestamp - lastTrendSampleUtc.Value).TotalSeconds >= TrendSampleIntervalSeconds))
                {
                    AddHistory(tick.Samples);
                    lastTrendSampleUtc = timestamp;
                }
            }
        }

        /// <summary>Çalışan makineler ara sıra birkaç dakikalığına durur.</summary>
        private Dictionary<int, MachineState> PlanStops(DateTime timestamp)
        {
            var requestedStates = new Dictionary<int, MachineState>();
            double stopProbability = StopsPerMachinePerHour * StepSeconds / 3600;

            foreach (SimulatedMachine machine in line.Machines)
            {
                if (_stopEndsAt.TryGetValue(machine.MachineId, out DateTime stopEndsAt))
                {
                    if (timestamp >= stopEndsAt)
                    {
                        _stopEndsAt.Remove(machine.MachineId);
                        requestedStates[machine.MachineId] = MachineState.Running;
                    }

                    continue;
                }

                if (random.NextDouble() < stopProbability)
                {
                    int stopMinutes = random.Next(MinimumStopMinutes, MaximumStopMinutes + 1);
                    _stopEndsAt[machine.MachineId] = timestamp.AddMinutes(stopMinutes);
                    requestedStates[machine.MachineId] = MachineState.Idle;
                }
            }

            return requestedStates;
        }

        private void ApplyStateChanges(IReadOnlyList<MachineStateChange> stateChanges, DateTime timestamp)
        {
            foreach (MachineStateChange change in stateChanges)
            {
                if (!machines.TryGetValue(change.MachineId, out Machine? machine)
                    || !machine.ChangeState(change.State, timestamp))
                {
                    continue;
                }

                if (openLogs.TryGetValue(change.MachineId, out MachineStateLog? openLog))
                {
                    openLog.Close(timestamp);
                }

                MachineStateLog newLog = MachineStateLog.Start(change.MachineId, change.State, timestamp);
                context.MachineStateLogs.Add(newLog);
                openLogs[change.MachineId] = newLog;
            }
        }

        private void AddCycles(IReadOnlyList<ProductionCycle> cycles)
        {
            context.ProductionCycles.AddRange(cycles);
            CycleCount += cycles.Count;
        }

        private void AddHistory(IReadOnlyList<TagSample> samples)
        {
            context.TagHistory.AddRange(samples.Select(sample => TagHistoryEntry.Create(sample.TagId, sample.Value)));
            HistoryEntryCount += samples.Count;
        }
    }
}
