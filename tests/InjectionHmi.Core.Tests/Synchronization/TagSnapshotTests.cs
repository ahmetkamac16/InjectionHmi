using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;

namespace InjectionHmi.Core.Tests.Synchronization;

public sealed class TagSnapshotTests
{
    [Fact]
    public void GetLimitStatus_GoodValueOutsideLimits_ReturnsStatus()
    {
        TagSnapshot tag = CreateTag(new TagValue(66, At(), DataQuality.Good));

        Assert.Equal(LimitStatus.AboveHigh, tag.GetLimitStatus());
    }

    [Fact]
    public void GetLimitStatus_BadQuality_ReturnsNull()
    {
        TagSnapshot tag = CreateTag(new TagValue(66, At(), DataQuality.Bad));

        Assert.Null(tag.GetLimitStatus());
    }

    [Fact]
    public void GetLimitStatus_NoValue_ReturnsNull()
    {
        TagSnapshot tag = CreateTag(value: null);

        Assert.Null(tag.GetLimitStatus());
    }

    [Fact]
    public void FindTag_MatchesMachineAndName()
    {
        TagSnapshot machineTag = CreateTag(value: null);
        TagSnapshot lineTag = machineTag with { Id = 41, MachineId = null, Name = LineTagNames.DryerDewPoint };
        HmiSnapshot snapshot = HmiSnapshot.Empty with { Tags = [machineTag, lineTag] };

        Assert.Same(machineTag, snapshot.FindTag(1, LineTagNames.MoldTemperature));
        Assert.Same(lineTag, snapshot.FindTag(null, LineTagNames.DryerDewPoint));
        Assert.Null(snapshot.FindTag(2, LineTagNames.MoldTemperature));
    }

    private static TagSnapshot CreateTag(TagValue? value) =>
        new(
            Id: 5,
            MachineId: 1,
            Name: LineTagNames.MoldTemperature,
            Unit: "°C",
            Description: "Kalıp sıcaklığı",
            DataType: TagDataType.Double,
            Limits: new LimitRange(55, 60, 65),
            Value: value);

    private static DateTime At() => new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
}
