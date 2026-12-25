using InjectionHmi.Core.Tags;

namespace InjectionHmi.Core.Tests.Tags;

public sealed class TagTests
{
    [Fact]
    public void ShouldRecordHistory_FirstValue_ReturnsTrue()
    {
        Tag tag = CreateTag(deadband: 0.5);

        Assert.True(tag.ShouldRecordHistory(previous: null, Value(60.0)));
    }

    [Fact]
    public void ShouldRecordHistory_ChangeWithinDeadband_ReturnsFalse()
    {
        Tag tag = CreateTag(deadband: 0.5);

        Assert.False(tag.ShouldRecordHistory(Value(60.0), Value(60.4)));
    }

    [Fact]
    public void ShouldRecordHistory_ChangeBeyondDeadband_ReturnsTrue()
    {
        Tag tag = CreateTag(deadband: 0.5);

        Assert.True(tag.ShouldRecordHistory(Value(60.0), Value(60.6)));
    }

    [Fact]
    public void ShouldRecordHistory_QualityChanged_ReturnsTrueEvenWithoutValueChange()
    {
        Tag tag = CreateTag(deadband: 0.5);

        Assert.True(tag.ShouldRecordHistory(Value(60.0), Value(60.0, DataQuality.Bad)));
    }

    [Fact]
    public void Limits_NoTarget_ReturnsNull()
    {
        Tag tag = CreateTag(deadband: 0);

        Assert.Null(tag.Limits);
        Assert.False(tag.HasInvalidLimits);
    }

    [Fact]
    public void SetLimits_ValidRange_ExposesSameLimits()
    {
        Tag tag = CreateTag(deadband: 0);
        var limits = new LimitRange(55, 60, 65);

        tag.SetLimits(limits);

        Assert.Equal(limits, tag.Limits);
    }

    [Fact]
    public void ClearLimits_RemovesLimits()
    {
        Tag tag = CreateTag(deadband: 0);
        tag.SetLimits(new LimitRange(55, 60, 65));

        tag.ClearLimits();

        Assert.Null(tag.Limits);
    }

    [Fact]
    public void Create_NegativeDeadband_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateTag(deadband: -1));
    }

    private static Tag CreateTag(double deadband) =>
        Tag.Create(
            name: "MoldTemperature",
            nodeId: "ns=2;s=L1.IMM01.MoldTemp",
            dataType: TagDataType.Double,
            unit: "°C",
            description: "Kalıp sıcaklığı",
            machineId: 1,
            deadband: deadband);

    private static TagValue Value(double value, DataQuality quality = DataQuality.Good) =>
        new(value, new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc), quality);
}
