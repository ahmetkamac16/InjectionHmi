namespace InjectionHmi.Core.Alarms;

/// <summary>
/// Alarm motoru: anlık görüntüyü düzenli aralıklarla değerlendirip alarmları oluşturur ve temizler.
/// İptal edilene kadar çalışır.
/// </summary>
public interface IAlarmMonitor
{
    Task RunAsync(CancellationToken cancellationToken);
}
