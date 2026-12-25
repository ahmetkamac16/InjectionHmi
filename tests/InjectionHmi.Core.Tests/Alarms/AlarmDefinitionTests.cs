using InjectionHmi.Core.Alarms;

namespace InjectionHmi.Core.Tests.Alarms;

public sealed class AlarmDefinitionTests
{
    [Theory]
    [InlineData(55.0, false)]
    [InlineData(55.1, true)]
    public void IsTriggeredBy_AboveThreshold(double value, bool expected)
    {
        AlarmDefinition alarm = CreateAlarm(AlarmCondition.AboveThreshold, threshold: 55, deadband: 2);

        Assert.Equal(expected, alarm.IsTriggeredBy(value));
    }

    [Theory]
    [InlineData(54.0, false)]
    [InlineData(53.0, true)]
    public void IsClearedBy_AboveThreshold_RequiresDeadband(double value, bool expected)
    {
        AlarmDefinition alarm = CreateAlarm(AlarmCondition.AboveThreshold, threshold: 55, deadband: 2);

        Assert.Equal(expected, alarm.IsClearedBy(value));
    }

    [Theory]
    [InlineData(3.0, false)]
    [InlineData(2.9, true)]
    public void IsTriggeredBy_BelowThreshold(double value, bool expected)
    {
        AlarmDefinition alarm = CreateAlarm(AlarmCondition.BelowThreshold, threshold: 3, deadband: 0.5);

        Assert.Equal(expected, alarm.IsTriggeredBy(value));
    }

    [Theory]
    [InlineData(3.2, false)]
    [InlineData(3.5, true)]
    public void IsClearedBy_BelowThreshold_RequiresDeadband(double value, bool expected)
    {
        AlarmDefinition alarm = CreateAlarm(AlarmCondition.BelowThreshold, threshold: 3, deadband: 0.5);

        Assert.Equal(expected, alarm.IsClearedBy(value));
    }

    [Theory]
    [InlineData(65.0, false)]
    [InlineData(65.5, true)]
    [InlineData(54.5, true)]
    public void IsTriggeredBy_DeviationFromTarget_WorksInBothDirections(double value, bool expected)
    {
        AlarmDefinition alarm = CreateAlarm(AlarmCondition.DeviationFromTarget, threshold: 5, deadband: 1);

        Assert.Equal(expected, alarm.IsTriggeredBy(value, targetValue: 60));
    }

    [Theory]
    [InlineData(64.5, false)]
    [InlineData(64.0, true)]
    public void IsClearedBy_DeviationFromTarget_RequiresDeadband(double value, bool expected)
    {
        AlarmDefinition alarm = CreateAlarm(AlarmCondition.DeviationFromTarget, threshold: 5, deadband: 1);

        Assert.Equal(expected, alarm.IsClearedBy(value, targetValue: 60));
    }

    [Fact]
    public void IsTriggeredBy_DeviationWithoutTarget_Throws()
    {
        AlarmDefinition alarm = CreateAlarm(AlarmCondition.DeviationFromTarget, threshold: 5, deadband: 1);

        Assert.Throws<InvalidOperationException>(() => alarm.IsTriggeredBy(70));
    }

    [Fact]
    public void Create_DeviationWithDeadbandNotSmallerThanThreshold_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateAlarm(AlarmCondition.DeviationFromTarget, threshold: 5, deadband: 5));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutOperatorAction_Throws(string operatorAction)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => AlarmDefinition.Create(
                "IMM01.MoldTemperatureDeviation",
                tagId: 1,
                AlarmCondition.AboveThreshold,
                threshold: 65,
                deadband: 1,
                delaySeconds: 30,
                AlarmPriority.Medium,
                message: "Kalıp sıcaklığı sapması",
                operatorAction: operatorAction));
    }

    private static AlarmDefinition CreateAlarm(AlarmCondition condition, double threshold, double deadband) =>
        AlarmDefinition.Create(
            code: "IMM01.TestAlarm",
            tagId: 1,
            condition: condition,
            threshold: threshold,
            deadband: deadband,
            delaySeconds: 30,
            priority: AlarmPriority.Medium,
            message: "Test alarmı",
            operatorAction: "Test aksiyonu");
}
