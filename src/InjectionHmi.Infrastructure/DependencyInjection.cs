using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Common;
using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.Core.Users;
using InjectionHmi.Core.WorkOrders;
using InjectionHmi.Infrastructure.Alarms;
using InjectionHmi.Infrastructure.Configuration;
using InjectionHmi.Infrastructure.Kpi;
using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Persistence.Readers;
using InjectionHmi.Infrastructure.Persistence.Writers;
using InjectionHmi.Infrastructure.Security;
using InjectionHmi.Infrastructure.Simulation;
using InjectionHmi.Infrastructure.Synchronization;
using InjectionHmi.Infrastructure.Users;
using InjectionHmi.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InjectionHmi.Infrastructure;

/// <summary>
/// Infrastructure katmanındaki servislerin DI kaydı.
/// Yalnızca uygulamanın giriş noktasından (WinForms/Program.cs) çağrılır.
/// </summary>
public static class DependencyInjection
{
    public const string ConnectionStringName = "HmiDatabase";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        string connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        // Her işlem kendi kısa ömürlü DbContext'ini factory'den alır.
        services.AddDbContextFactory<HmiDbContext>(options => options.UseSqlServer(connectionString));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(PlantOptions.FromConfiguration(configuration));
        services.AddSingleton(SynchronizationOptions.FromConfiguration(configuration));

        // Yazma tarafı: değerler oluştukları anda veritabanına yazılır.
        services.AddSingleton<ITagValueWriter, TagValueWriter>();
        services.AddSingleton<IProductionRecorder, ProductionRecorder>();
        services.AddSingleton<IAlarmEventStore, AlarmEventStore>();
        services.AddSingleton<IDowntimeService, DowntimeService>();
        services.AddSingleton<IScrapEntryService, ScrapEntryService>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IAuthenticationService, AuthenticationService>();
        services.AddSingleton<IUserService, UserService>();

        // Okuma tarafı: veritabanı düzenli okunur, ekranlar anlık görüntüyü kullanır.
        services.AddSingleton<IHmiStateStore, HmiStateStore>();
        services.AddSingleton<ITagHistoryReader, TagHistoryReader>();
        services.AddSingleton<IShiftKpiReader, ShiftKpiReader>();
        services.AddSingleton<IProductionStatusReader, ProductionStatusReader>();
        services.AddSingleton<IDowntimeReasonReader, DowntimeReasonReader>();
        services.AddSingleton<IHmiSynchronizer, DatabaseSynchronizer>();
        services.AddSingleton<IDatabaseStartupCheck, DatabaseStartupCheck>();

        // Alarm motoru: anlık görüntüyü değerlendirip alarmları oluşturur ve temizler.
        services.AddSingleton(AlarmMonitorOptions.FromConfiguration(configuration));
        services.AddSingleton<IAlarmMonitor, AlarmMonitor>();

        // Simülasyon: sentetik proses verisi üretir ve yazma tarafını kullanır.
        services.AddSingleton(SimulationOptions.FromConfiguration(configuration));
        services.AddSingleton<HistoryBackfiller>();
        services.AddSingleton<ProcessSimulator>();
        services.AddSingleton<IProcessSimulator>(provider => provider.GetRequiredService<ProcessSimulator>());
        services.AddSingleton<ISimulationControl>(provider => provider.GetRequiredService<ProcessSimulator>());

        return services;
    }
}
