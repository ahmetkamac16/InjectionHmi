namespace InjectionHmi.Core.Synchronization;

public sealed class HmiStateStore : IHmiStateStore
{
    private HmiSnapshot _current = HmiSnapshot.Empty;

    public event EventHandler<HmiSnapshot>? SnapshotChanged;

    public HmiSnapshot Current => Volatile.Read(ref _current);

    public void Publish(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        Volatile.Write(ref _current, snapshot);
        SnapshotChanged?.Invoke(this, snapshot);
    }
}
