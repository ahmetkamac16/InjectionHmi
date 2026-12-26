using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Shifts;
using InjectionHmi.Core.Tags;
using InjectionHmi.Core.Users;
using InjectionHmi.Core.WorkOrders;
using InjectionHmi.Infrastructure.Persistence.Converters;
using InjectionHmi.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence;

public sealed class HmiDbContext(DbContextOptions<HmiDbContext> options) : DbContext(options)
{
    private const int EnumMaxLength = 32;
    private const int DefaultStringMaxLength = 256;
    private const int TimestampPrecision = 3;

    public DbSet<Machine> Machines => Set<Machine>();

    public DbSet<MachineStateLog> MachineStateLogs => Set<MachineStateLog>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<TagCurrentValue> TagCurrentValues => Set<TagCurrentValue>();

    public DbSet<TagHistoryEntry> TagHistory => Set<TagHistoryEntry>();

    public DbSet<AlarmDefinition> AlarmDefinitions => Set<AlarmDefinition>();

    public DbSet<AlarmEvent> AlarmEvents => Set<AlarmEvent>();

    public DbSet<ProductionCycle> ProductionCycles => Set<ProductionCycle>();

    public DbSet<Shift> Shifts => Set<Shift>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    public DbSet<DowntimeReason> DowntimeReasons => Set<DowntimeReason>();

    public DbSet<DowntimeEvent> DowntimeEvents => Set<DowntimeEvent>();

    public DbSet<ManualScrapEntry> ManualScrapEntries => Set<ManualScrapEntry>();

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HmiDbContext).Assembly);
        MasterData.Apply(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Enum'lar SSMS'te okunabilsin diye metin olarak saklanır.
        configurationBuilder.Properties<Enum>()
            .HaveConversion<string>()
            .HaveMaxLength(EnumMaxLength);

        // Tüm zamanlar UTC saklanır; okunurken de UTC olarak işaretlenir.
        configurationBuilder.Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>()
            .HavePrecision(TimestampPrecision);

        configurationBuilder.Properties<DateTime?>()
            .HaveConversion<UtcDateTimeConverter>()
            .HavePrecision(TimestampPrecision);

        // nvarchar(max) yerine sınırlı uzunluk; gereken yerlerde konfigürasyonda daraltılır.
        configurationBuilder.Properties<string>()
            .HaveMaxLength(DefaultStringMaxLength);
    }
}
