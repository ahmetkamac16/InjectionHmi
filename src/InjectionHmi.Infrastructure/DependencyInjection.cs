using InjectionHmi.Core.Common;
using InjectionHmi.Infrastructure.Persistence;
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

        return services;
    }
}
