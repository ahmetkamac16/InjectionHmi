using InjectionHmi.Core.Common;

namespace InjectionHmi.Infrastructure.Tests.Support;

internal sealed class FixedClock(DateTime utcNow) : IClock
{
    public DateTime UtcNow { get; } = utcNow;
}
