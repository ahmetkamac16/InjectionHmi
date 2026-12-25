using InjectionHmi.Core.Alarms;
using Microsoft.Extensions.Hosting;

namespace InjectionHmi.WinForms.Hosting;

/// <summary>
/// Alarm motorunu uygulama açık olduğu sürece arka planda çalıştırır.
/// </summary>
internal sealed class AlarmMonitorHostedService(IAlarmMonitor alarmMonitor) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => alarmMonitor.RunAsync(stoppingToken);
}
