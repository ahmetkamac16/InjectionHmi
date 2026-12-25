using InjectionHmi.Core.Simulation;
using Microsoft.Extensions.Hosting;

namespace InjectionHmi.WinForms.Hosting;

/// <summary>
/// Simülasyon döngüsünü uygulama açık olduğu sürece arka planda çalıştırır.
/// </summary>
internal sealed class SimulationHostedService(IProcessSimulator simulator) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => simulator.RunAsync(stoppingToken);
}
