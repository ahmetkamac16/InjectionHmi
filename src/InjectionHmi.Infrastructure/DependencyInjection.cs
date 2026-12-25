using InjectionHmi.Core.Common;
using InjectionHmi.Infrastructure.Time;
using Microsoft.Extensions.DependencyInjection;

namespace InjectionHmi.Infrastructure;

/// <summary>
/// Infrastructure katmanındaki servislerin DI kaydı.
/// Yalnızca uygulamanın giriş noktasından (WinForms/Program.cs) çağrılır.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IClock, SystemClock>();

        return services;
    }
}
