using InjectionHmi.Core.Tags;

namespace InjectionHmi.Core.Tests.Tags;

public sealed class TagCurrentValueTests
{
    [Fact]
    public void Apply_NewerValue_UpdatesCurrentValue()
    {
        TagCurrentValue current = TagCurrentValue.Create(1, Value(60.0, secondsAfterStart: 0));

        bool applied = current.Apply(Value(61.5, secondsAfterStart: 1));

        Assert.True(applied);
        Assert.Equal(61.5, current.Value);
    }

    [Fact]
    public void Apply_OlderValue_IsRejected()
    {
        TagCurrentValue current = TagCurrentValue.Create(1, Value(60.0, secondsAfterStart: 10));

        bool applied = current.Apply(Value(99.0, secondsAfterStart: 5));

        Assert.False(applied);
        Assert.Equal(60.0, current.Value);
    }

    [Fact]
    public void ToTagValue_ReturnsStoredValue()
    {
        TagValue value = Value(60.0, secondsAfterStart: 0, DataQuality.Uncertain);
        TagCurrentValue current = TagCurrentValue.Create(1, value);

        Assert.Equal(value, current.ToTagValue());
    }

    private static TagValue Value(double value, int secondsAfterStart, DataQuality quality = DataQuality.Good) =>
        new(value, new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(secondsAfterStart), quality);
}
