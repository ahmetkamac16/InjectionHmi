using InjectionHmi.Core.Common;

namespace InjectionHmi.Infrastructure.Tests.Support;

/// <summary>
/// Testte zamanı ileri almak için (örn. alarm gecikmesini beklemeden denemek).
/// </summary>
internal sealed class MutableClock(DateTime utcNow) : IClock
{
    public DateTime UtcNow { get; set; } = utcNow;
}
