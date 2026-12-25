using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Tags;
using InjectionHmi.Core.WorkOrders;
using InjectionHmi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Simülasyon ilk açıldığında son birkaç saatin verisini üretir: iş emirleri, çevrimler,
/// makine durumları, sebepli duruşlar ve son 30 dakikanın trend verisi. Böylece vardiya OEE'si
/// ve trendler uygulama açılır açılmaz dolu görünür. Aynı modeller kullanıldığı için canlı
/// simülasyon (sayaçlar, sıcaklıklar, iş emirleri) üretilen verinin kaldığı yerden devam eder.
/// </summary>
internal sealed class HistoryBackfiller(
    IDbContextFactory<HmiDbContext> contextFactory,
    SimulationOptions options,
    ILogger<HistoryBackfiller> logger)
{
    public const string SimulatedOperatorName = "Simülasyon";

    private const double StepSeconds = 5;
    private const int TrendMinutes = 30;
    private const int TrendSampleIntervalSeconds = 10;
    private const double StopsPerMachinePerHour = 0.6;
    private const int MinimumStopMinutes = 5;
    private const int MaximumStopMinutes = 20;
    private const int RandomSeedOffset = 1000;
    private const int PlannerSeedOffset = 3000;

    // Duruşların bir kısmına sebep girilmemiş olsun; operatör ekranında tamamlanacak.
    private const double UnassignedStopRatio = 0.15;

    // Duruş sebebi, sebebin makineyi hangi duruma soktuğu ve görülme ağırlığı.
    private static readonly StopProfile[] _stopProfiles =
    [
        new("Break", MachineState.Idle, Weight: 25),
        new("MoldChange", MachineState.Setup, Weight: 15),
        new("PlannedMaintenance", MachineState.Setup, Weight: 5),
        new("MachineBreakdown", MachineState.Fault, Weight: 10),
        new("MoldBreakdown", MachineState.Fault, Weight: 5),
        new("MaterialShortage", MachineState.Idle, Weight: 15),
        new("QualityHold", MachineState.Idle, Weight: 15),
        new("NoOperator", MachineState.Idle, Weight: 10),
    ];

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

        Dictionary<string, int> reasonIds = await context.DowntimeReasons
            .AsNoTracking()
            .ToDictionaryAsync(reason => reason.Code, reason => reason.Id, StringComparer.Ordinal, cancellationToken);

        var openRecords = new OpenRecords(
            await CloseOpenLogsAsync(context, startUtc, cancellationToken),
            await CloseOpenDowntimesAsync(context, startUtc, cancellationToken));

        var planner = new WorkOrderPlanner(new Random(options.RandomSeed + PlannerSeedOffset));
        await context.SaveChangesAsync(cancellationToken);
        IReadOnlyDictionary<int, MachineOrders> orders = await planner.EnsureQueueAsync(context, startUtc, cancellationToken);

        var backfill = new BackfillRun(
            line,
            context,
            machines,
            openRecords,
            reasonIds,
            planner,
            orders,
            new Random(options.RandomSeed + RandomSeedOffset));

        await backfill.RunAsync(startUtc, nowUtc, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Backfilled {Cycles} cycles, {Stops} stops and {HistoryEntries} history entries from {Start} to {End}.",
            backfill.CycleCount,
            backfill.StopCount,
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

    private static async Task<Dictionary<int, DowntimeEvent>> CloseOpenDowntimesAsync(
        HmiDbContext context,
        DateTime startUtc,
        CancellationToken cancellationToken)
    {
        List<DowntimeEvent> openDowntimes = await context.DowntimeEvents
            .Where(downtime => downtime.EndedAt == null)
            .ToListAsync(cancellationToken);

        foreach (DowntimeEvent downtime in openDowntimes.Where(downtime => downtime.StartedAt <= startUtc))
        {
            downtime.End(startUtc);
        }

        return openDowntimes
            .Where(downtime => downtime.IsOpen)
            .GroupBy(downtime => downtime.MachineId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(downtime => downtime.StartedAt).First());
    }

    private sealed record StopProfile(string ReasonCode, MachineState State, int Weight);

    private sealed record OpenRecords(
        Dictionary<int, MachineStateLog> StateLogs,
        Dictionary<int, DowntimeEvent> Downtimes);

    /// <summary>
    /// Tek bir geriye dönük üretim çalışması: modeli adım adım ilerletir ve kayıtları bağlama ekler.
    /// </summary>
    private sealed class BackfillRun(
        SimulatedLine line,
        HmiDbContext context,
        Dictionary<int, Machine> machines,
        OpenRecords openRecords,
        Dictionary<string, int> reasonIds,
        WorkOrderPlanner planner,
        IReadOnlyDictionary<int, MachineOrders> initialOrders,
        Random random)
    {
        private readonly Dictionary<int, DateTime> _stopEndsAt = [];
        private readonly Dictionary<int, int?> _pendingStopReasons = [];
        private IReadOnlyDictionary<int, MachineOrders> _orders = initialOrders;

        public int CycleCount { get; private set; }

        public int StopCount { get; private set; }

        public int HistoryEntryCount { get; private set; }

        public async Task RunAsync(DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken)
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
                await AddCyclesAsync(tick.Cycles, timestamp, cancellationToken);

                if (timestamp >= trendStartUtc
                    && (lastTrendSampleUtc is null || (timestamp - lastTrendSampleUtc.Value).TotalSeconds >= TrendSampleIntervalSeconds))
                {
                    AddHistory(tick.Samples);
                    lastTrendSampleUtc = timestamp;
                }
            }
        }

        /// <summary>Çalışan makineler ara sıra, bir sebeple birkaç dakikalığına durur.</summary>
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
                    StopProfile profile = PickStopProfile();
                    int stopMinutes = random.Next(MinimumStopMinutes, MaximumStopMinutes + 1);

                    _stopEndsAt[machine.MachineId] = timestamp.AddMinutes(stopMinutes);
                    _pendingStopReasons[machine.MachineId] = random.NextDouble() < UnassignedStopRatio
                        ? null
                        : reasonIds.GetValueOrDefault(profile.ReasonCode);
                    requestedStates[machine.MachineId] = profile.State;
                }
            }

            return requestedStates;
        }

        private StopProfile PickStopProfile()
        {
            int roll = random.Next(_stopProfiles.Sum(profile => profile.Weight));

            foreach (StopProfile profile in _stopProfiles)
            {
                if (roll < profile.Weight)
                {
                    return profile;
                }

                roll -= profile.Weight;
            }

            return _stopProfiles[^1];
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

                if (openRecords.StateLogs.TryGetValue(change.MachineId, out MachineStateLog? openLog))
                {
                    openLog.Close(timestamp);
                }

                MachineStateLog newLog = MachineStateLog.Start(change.MachineId, change.State, timestamp);
                context.MachineStateLogs.Add(newLog);
                openRecords.StateLogs[change.MachineId] = newLog;

                UpdateDowntime(change, timestamp);
            }
        }

        // Canlı kayıttaki (ProductionRecorder) kuralın aynısı: durunca aç, çalışınca kapat.
        private void UpdateDowntime(MachineStateChange change, DateTime timestamp)
        {
            openRecords.Downtimes.TryGetValue(change.MachineId, out DowntimeEvent? openDowntime);

            if (change.State.IsStopped())
            {
                if (openDowntime is not null)
                {
                    return;
                }

                DowntimeEvent downtime = DowntimeEvent.Start(change.MachineId, timestamp);

                if (_pendingStopReasons.Remove(change.MachineId, out int? reasonId) && reasonId is > 0)
                {
                    downtime.AssignReason(reasonId.Value, SimulatedOperatorName, timestamp);
                }

                context.DowntimeEvents.Add(downtime);
                openRecords.Downtimes[change.MachineId] = downtime;
                StopCount++;
                return;
            }

            if (openDowntime is not null)
            {
                openDowntime.End(timestamp);
                openRecords.Downtimes.Remove(change.MachineId);
            }
        }

        private async Task AddCyclesAsync(
            IReadOnlyList<ProductionCycle> cycles,
            DateTime timestamp,
            CancellationToken cancellationToken)
        {
            bool needsPlanning = false;

            foreach (ProductionCycle cycle in cycles)
            {
                if (_orders.TryGetValue(cycle.MachineId, out MachineOrders? orders)
                    && orders.Active.Status == WorkOrderStatus.Active)
                {
                    WorkOrder? started = WorkOrderFlow.RecordCycle(orders.Active, cycle, orders.Next);
                    needsPlanning |= started is not null || orders.Active.Status != WorkOrderStatus.Active;
                }

                context.ProductionCycles.Add(cycle);
                CycleCount++;
            }

            if (needsPlanning)
            {
                // Biten iş emrinin yerine sıradaki başladı; kuyruğa yenisi eklenir.
                await context.SaveChangesAsync(cancellationToken);
                _orders = await planner.EnsureQueueAsync(context, timestamp, cancellationToken);
            }
        }

        private void AddHistory(IReadOnlyList<TagSample> samples)
        {
            context.TagHistory.AddRange(samples.Select(sample => TagHistoryEntry.Create(sample.TagId, sample.Value)));
            HistoryEntryCount += samples.Count;
        }
    }
}
