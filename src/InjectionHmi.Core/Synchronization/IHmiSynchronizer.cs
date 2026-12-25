namespace InjectionHmi.Core.Synchronization;

/// <summary>
/// Veritabanını düzenli aralıklarla okuyup anlık görüntüyü güncelleyen döngü.
/// İptal edilene kadar çalışır.
/// </summary>
public interface IHmiSynchronizer
{
    Task RunAsync(CancellationToken cancellationToken);
}
