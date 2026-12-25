using InjectionHmi.Core.Common;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Tags;
using InjectionHmi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Hattı simüle eder ve her turda sonuçları veritabanına yazar: tag değerleri, tamamlanan
/// çevrimler ve makine durum değişiklikleri. Her makinede iş emri kuyruğunun dolu kalmasını da sağlar. Ekranlar bu verileri eşzamanlama döngüsü
/// üzerinden, veritabanından okuyarak görür.
/// </summary>
internal sealed class ProcessSimulator(
    IDbContextFactory<HmiDbContext> contextFactory,
    ITagValueWriter tagValueWriter,
    IProductionRecorder productionRecorder,
    IClock clock,
    SimulationOptions options,
    HistoryBackfiller historyBackfiller,
    ILogger<ProcessSimulator> logger) : IProcessSimulator, ISimulationControl
{
    // Uzun bir duraklamadan (örn. bağlantı kopması) sonra model tek seferde çok ilerlemesin.
    private const int MaxTicksPerStep = 5;

    // İş emri kuyruğu bu aralıkla kontrol edilir (gerçek zaman).
    private static readonly TimeSpan _planningInterval = TimeSpan.FromSeconds(30);
    private const int PlannerSeedOffset = 2000;

    private readonly Lock _gate = new();
    private readonly Dictionary<int, MachineFault> _machineFaults = [];
    private readonly Dictionary<int, MachineState> _requestedStates = [];
    private double _timeScale = options.TimeScale;
    private bool _isDryerFaulty;

    // Yalnızca simülasyon döngüsünün thread'inde kullanılır.
    private SimulatedLine? _line;
    private DateTime? _lastTickAt;
    private DateTime? _lastPlannedAt;
    private readonly WorkOrderPlanner _planner = new(new Random(options.RandomSeed + PlannerSeedOffset));

    public bool IsEnabled => options.Enabled;

    public double TimeScale
    {
        get
        {
            lock (_gate)
            {
                return _timeScale;
            }
        }
    }

    public bool IsDryerFaulty
    {
        get
        {
            lock (_gate)
            {
                return _isDryerFaulty;
            }
        }
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (!options.Enabled)
        {
            logger.LogInformation("Process simulation is disabled.");
            return;
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            TimeSpan delay = options.TickInterval;

            try
            {
                await TickOnceAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Simulation tick failed. Retrying in {RetryInterval}.",
                    options.RetryInterval);

                // Yeniden bağlanınca hat veritabanından tekrar yüklenir.
                _line = null;
                _lastTickAt = null;
                delay = options.RetryInterval;
            }

            try
            {
                await Task.Delay(delay, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        await MarkMachinesOfflineAsync();
    }

    public void SetTimeScale(double timeScale)
    {
        if (!SimulationOptions.IsValidTimeScale(timeScale))
        {
            throw new ArgumentOutOfRangeException(nameof(timeScale));
        }

        lock (_gate)
        {
            _timeScale = timeScale;
        }
    }

    public MachineFault GetMachineFault(int machineId)
    {
        lock (_gate)
        {
            return _machineFaults.GetValueOrDefault(machineId, MachineFault.None);
        }
    }

    public void SetMachineFault(int machineId, MachineFault fault)
    {
        if (!Enum.IsDefined(fault))
        {
            throw new ArgumentOutOfRangeException(nameof(fault));
        }

        lock (_gate)
        {
            _machineFaults[machineId] = fault;
        }
    }

    public void SetDryerFault(bool isFaulty)
    {
        lock (_gate)
        {
            _isDryerFaulty = isFaulty;
        }
    }

    public void RequestMachineState(int machineId, MachineState state)
    {
        if (!Enum.IsDefined(state) || state == MachineState.Unknown)
        {
            throw new ArgumentOutOfRangeException(nameof(state));
        }

        lock (_gate)
        {
            _requestedStates[machineId] = state;
        }
    }

    /// <summary>
    /// Tek bir simülasyon turu. Testler tarafından da doğrudan çağrılır.
    /// </summary>
    internal async Task TickOnceAsync(CancellationToken cancellationToken)
    {
        _line ??= await LoadLineAsync(cancellationToken);

        DateTime now = clock.UtcNow;
        await EnsureWorkOrdersAsync(now, cancellationToken);
        double elapsedSeconds = GetElapsedSeconds(now);
        LineTick tick;

        lock (_gate)
        {
            tick = _line.Advance(
                elapsedSeconds * _timeScale,
                now,
                _machineFaults,
                _requestedStates,
                _isDryerFaulty);

            _requestedStates.Clear();
        }

        foreach (MachineStateChange change in tick.StateChanges)
        {
            await productionRecorder.ChangeMachineStateAsync(change.MachineId, change.State, now, cancellationToken);
        }

        foreach (ProductionCycle cycle in tick.Cycles)
        {
            await productionRecorder.RecordCycleAsync(cycle, cancellationToken);
        }

        await tagValueWriter.WriteAsync(tick.Samples, cancellationToken);
    }

    private async Task EnsureWorkOrdersAsync(DateTime now, CancellationToken cancellationToken)
    {
        if (_lastPlannedAt is { } lastPlannedAt && now - lastPlannedAt < _planningInterval)
        {
            return;
        }

        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await _planner.EnsureQueueAsync(context, now, cancellationToken);
        _lastPlannedAt = now;
    }

    private double GetElapsedSeconds(DateTime now)
    {
        double tickSeconds = options.TickInterval.TotalSeconds;
        double elapsedSeconds = _lastTickAt is null
            ? tickSeconds
            : Math.Clamp((now - _lastTickAt.Value).TotalSeconds, 0, tickSeconds * MaxTicksPerStep);

        _lastTickAt = now;
        return elapsedSeconds;
    }

    private async Task<SimulatedLine> LoadLineAsync(CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        List<Machine> machines = await context.Machines
            .AsNoTracking()
            .OrderBy(machine => machine.Id)
            .ToListAsync(cancellationToken);

        List<Tag> tags = await context.Tags.AsNoTracking().ToListAsync(cancellationToken);

        // Sayaçlar kaldığı yerden devam etsin.
        Dictionary<int, double> currentValues = await context.TagCurrentValues
            .AsNoTracking()
            .ToDictionaryAsync(value => value.TagId, value => value.Value, cancellationToken);

        var simulatedMachines = new List<SimulatedMachine>();

        foreach (Machine machine in machines)
        {
            Dictionary<string, int> tagIds = tags
                .Where(tag => tag.MachineId == machine.Id)
                .ToDictionary(tag => tag.Name, tag => tag.Id, StringComparer.Ordinal);

            EnsureMachineTagsExist(machine.Code, tagIds);

            var model = new MachineProcessModel(
                machine.IdealCycleTimeSeconds,
                new Random(options.RandomSeed + machine.Id),
                ReadCounter(currentValues, tagIds[ProcessTagNames.GoodCount]),
                ReadCounter(currentValues, tagIds[ProcessTagNames.ScrapCount]));

            simulatedMachines.Add(new SimulatedMachine(machine.Id, model, tagIds));
        }

        Tag dryerDewPointTag = tags.SingleOrDefault(
                tag => tag.MachineId is null && tag.Name == ProcessTagNames.DryerDewPoint)
            ?? throw new InvalidOperationException(
                $"Line tag '{ProcessTagNames.DryerDewPoint}' is missing from the master data.");

        lock (_gate)
        {
            // Açılışta tüm makineler çalışır durumda başlar (başka bir istek yoksa).
            foreach (Machine machine in machines)
            {
                _requestedStates.TryAdd(machine.Id, MachineState.Running);
            }
        }

        logger.LogInformation("Simulation loaded {MachineCount} machines.", simulatedMachines.Count);

        var line = new SimulatedLine(simulatedMachines, new DryerModel(new Random(options.RandomSeed)), dryerDewPointTag.Id);
        await historyBackfiller.BackfillAsync(line, clock.UtcNow, cancellationToken);

        return line;
    }

    /// <summary>
    /// Uygulama kapanırken makineler "Bilinmiyor" durumuna alınır. Aksi halde açık kalan
    /// "Çalışıyor" kaydı, uygulamanın kapalı kaldığı süreyi de çalışma süresi olarak saydırır.
    /// </summary>
    private async Task MarkMachinesOfflineAsync()
    {
        if (_line is null)
        {
            return;
        }

        DateTime nowUtc = clock.UtcNow;

        foreach (SimulatedMachine machine in _line.Machines)
        {
            try
            {
                await productionRecorder.ChangeMachineStateAsync(
                    machine.MachineId,
                    MachineState.Unknown,
                    nowUtc,
                    CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Could not mark machine {MachineId} as offline.", machine.MachineId);
            }
        }
    }

    private static void EnsureMachineTagsExist(string machineCode, Dictionary<string, int> tagIds)
    {
        string[] missingTags = ProcessTagNames.MachineTags.Where(name => !tagIds.ContainsKey(name)).ToArray();

        if (missingTags.Length > 0)
        {
            throw new InvalidOperationException(
                $"Machine '{machineCode}' is missing tags in the master data: {string.Join(", ", missingTags)}.");
        }
    }

    private static long ReadCounter(Dictionary<int, double> currentValues, int tagId) =>
        currentValues.TryGetValue(tagId, out double value) ? Math.Max(0, (long)Math.Round(value)) : 0;
}
