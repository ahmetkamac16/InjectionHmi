using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Common;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InjectionHmi.Infrastructure.Synchronization;

/// <summary>
/// Veritabanını düzenli aralıklarla okuyup anlık görüntüyü yayınlar.
/// Her turda önce Change Tracking ile hangi tabloların değiştiği bulunur; yalnızca onlar
/// yeniden okunur. Böylece SSMS'ten yapılan bir değişiklik de bir tur içinde ekrana yansır.
/// </summary>
internal sealed class DatabaseSynchronizer(
    IDbContextFactory<HmiDbContext> contextFactory,
    IHmiStateStore stateStore,
    IClock clock,
    SynchronizationOptions options,
    ILogger<DatabaseSynchronizer> logger) : IHmiSynchronizer
{
    private IReadOnlyList<Machine> _machines = [];
    private IReadOnlyList<Tag> _tags = [];
    private Dictionary<int, AlarmDefinition> _alarmDefinitions = new();
    private Dictionary<int, TagCurrentValue> _currentValues = new();
    private IReadOnlyList<AlarmEvent> _listedAlarmEvents = [];

    // Son başarılı turda okunan Change Tracking sürümü. null: tam yükleme gerekiyor.
    private long? _lastSynchronizedVersion;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TimeSpan delay = options.PollInterval;

            try
            {
                await SynchronizeOnceAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Database synchronization failed. Retrying in {RetryInterval}.",
                    options.RetryInterval);

                PublishDisconnected();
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
    }

    /// <summary>
    /// Tek bir eşzamanlama turu. Testler tarafından da doğrudan çağrılır.
    /// </summary>
    internal async Task SynchronizeOnceAsync(CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var changeTracking = new ChangeTrackingReader(context);

        // Sürüm, veriden ÖNCE okunur: okuma sırasında gelen değişiklikler bir sonraki turda yakalanır.
        long currentVersion = await changeTracking.GetCurrentVersionAsync(cancellationToken);
        IReadOnlySet<string> changedTables = await DetectChangedTablesAsync(changeTracking, cancellationToken);

        await ReloadAsync(context, changedTables, cancellationToken);

        _lastSynchronizedVersion = currentVersion;
        stateStore.Publish(BuildSnapshot());
    }

    private async Task<IReadOnlySet<string>> DetectChangedTablesAsync(
        ChangeTrackingReader changeTracking,
        CancellationToken cancellationToken)
    {
        if (_lastSynchronizedVersion is null)
        {
            return TrackedTables.All;
        }

        long minimumValidVersion = await changeTracking.GetMinimumValidVersionAsync(cancellationToken);

        if (_lastSynchronizedVersion.Value < minimumValidVersion)
        {
            // Değişiklik kayıtları temizlenmiş (uzun süre bağlantı yoktu); her şey yeniden okunur.
            return TrackedTables.All;
        }

        return await changeTracking.GetChangedTablesAsync(_lastSynchronizedVersion.Value, cancellationToken);
    }

    private async Task ReloadAsync(
        HmiDbContext context,
        IReadOnlySet<string> changedTables,
        CancellationToken cancellationToken)
    {
        if (changedTables.Contains(TrackedTables.Machines))
        {
            _machines = await context.Machines
                .AsNoTracking()
                .OrderBy(machine => machine.Id)
                .ToListAsync(cancellationToken);
        }

        if (changedTables.Contains(TrackedTables.Tags))
        {
            _tags = await context.Tags
                .AsNoTracking()
                .OrderBy(tag => tag.Id)
                .ToListAsync(cancellationToken);
        }

        if (changedTables.Contains(TrackedTables.AlarmDefinitions))
        {
            _alarmDefinitions = await context.AlarmDefinitions
                .AsNoTracking()
                .ToDictionaryAsync(definition => definition.Id, cancellationToken);
        }

        if (changedTables.Contains(TrackedTables.TagCurrentValues))
        {
            _currentValues = await context.TagCurrentValues
                .AsNoTracking()
                .ToDictionaryAsync(value => value.TagId, cancellationToken);
        }

        if (changedTables.Contains(TrackedTables.AlarmEvents))
        {
            // Alarm listesinde kapanmamış tüm alarmlar gösterilir (onaysız temizlenenler dahil).
            _listedAlarmEvents = await context.AlarmEvents
                .AsNoTracking()
                .Where(alarm => alarm.State != AlarmState.Closed)
                .OrderByDescending(alarm => alarm.RaisedAt)
                .ToListAsync(cancellationToken);
        }
    }

    private HmiSnapshot BuildSnapshot()
    {
        MachineSnapshot[] machines = _machines.Select(machine => SnapshotMapper.ToSnapshot(machine)).ToArray();

        TagSnapshot[] tags = _tags
            .Select(tag => SnapshotMapper.ToSnapshot(tag, _currentValues.GetValueOrDefault(tag.Id)))
            .ToArray();

        // Alarmın hangi makineye ait olduğu, bağlı olduğu tag'den bulunur.
        Dictionary<int, int?> machineIdByTagId = _tags.ToDictionary(tag => tag.Id, tag => tag.MachineId);

        AlarmSnapshot[] alarms = _listedAlarmEvents
            .Where(alarm => _alarmDefinitions.ContainsKey(alarm.AlarmDefinitionId))
            .Select(alarm =>
            {
                AlarmDefinition definition = _alarmDefinitions[alarm.AlarmDefinitionId];
                int? machineId = machineIdByTagId.GetValueOrDefault(definition.TagId);
                return SnapshotMapper.ToSnapshot(alarm, definition, machineId);
            })
            .ToArray();

        return new HmiSnapshot(ConnectionStatus.Connected, clock.UtcNow, machines, tags, alarms)
        {
            AlarmDefinitions = _alarmDefinitions.Values.OrderBy(definition => definition.Id).ToArray(),
        };
    }

    private void PublishDisconnected()
    {
        // Bağlantı geri geldiğinde değişiklik kayıtlarına güvenmeden tam yükleme yapılır.
        _lastSynchronizedVersion = null;

        if (stateStore.Current.Connection != ConnectionStatus.Disconnected)
        {
            stateStore.Publish(stateStore.Current.AsDisconnected());
        }
    }
}
