using InjectionHmi.Core.Synchronization;
using Microsoft.Extensions.Hosting;

namespace InjectionHmi.WinForms.Hosting;

/// <summary>
/// Eşzamanlama döngüsünü uygulama açık olduğu sürece arka planda çalıştırır.
/// </summary>
internal sealed class SynchronizationHostedService(IHmiSynchronizer synchronizer) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => synchronizer.RunAsync(stoppingToken);
}
