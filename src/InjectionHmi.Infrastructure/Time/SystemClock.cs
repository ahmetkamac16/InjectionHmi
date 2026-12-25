using InjectionHmi.Core.Common;

namespace InjectionHmi.Infrastructure.Time;

/// <summary>
/// Gerçek sistem saatini döndüren IClock uygulaması.
/// </summary>
internal sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
