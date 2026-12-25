namespace InjectionHmi.Core.Synchronization;

/// <summary>
/// En son anlık görüntüyü tutar ve değiştiğinde haber verir.
/// SnapshotChanged olayı arka plan thread'inden tetiklenebilir.
/// </summary>
public interface IHmiStateStore
{
    HmiSnapshot Current { get; }

    event EventHandler<HmiSnapshot>? SnapshotChanged;

    void Publish(HmiSnapshot snapshot);
}
