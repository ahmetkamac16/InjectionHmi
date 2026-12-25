using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;

namespace InjectionHmi.Core.Tests.Alarms;

public sealed class AlarmEvaluatorTests
{
    private const int CushionTagId = 2;
    private const int DelaySeconds = 90;
    private const long ActiveEventId = 42;

    [Fact]
    public void Evaluate_ConditionShorterThanDelay_DoesNotRaise()
    {
        var evaluator = new AlarmEvaluator();
        AlarmDefinition definition = CreateCushionLowAlarm();

        Assert.Empty(evaluator.Evaluate(Snapshot(definition, Cushion(2.5)), At(0)));
        Assert.Empty(evaluator.Evaluate(Snapshot(definition, Cushion(2.5)), At(DelaySeconds - 1)));
    }

    [Fact]
    public void Evaluate_ConditionLastsForDelay_Raises()
    {
        var evaluator = new AlarmEvaluator();
        AlarmDefinition definition = CreateCushionLowAlarm();

        evaluator.Evaluate(Snapshot(definition, Cushion(2.5)), At(0));
        IReadOnlyList<AlarmAction> actions = evaluator.Evaluate(Snapshot(definition, Cushion(2.4)), At(DelaySeconds));

        AlarmAction action = Assert.Single(actions);
        Assert.Equal(AlarmActionKind.Raise, action.Kind);
        Assert.Equal(2.4, action.Value);
    }

    [Fact]
    public void Evaluate_ConditionInterrupted_RestartsDelay()
    {
        var evaluator = new AlarmEvaluator();
        AlarmDefinition definition = CreateCushionLowAlarm();

        evaluator.Evaluate(Snapshot(definition, Cushion(2.5)), At(0));
        evaluator.Evaluate(Snapshot(definition, Cushion(3.2)), At(60));
        evaluator.Evaluate(Snapshot(definition, Cushion(2.5)), At(100));

        Assert.Empty(evaluator.Evaluate(Snapshot(definition, Cushion(2.5)), At(100 + DelaySeconds - 1)));
        Assert.Single(evaluator.Evaluate(Snapshot(definition, Cushion(2.5)), At(100 + DelaySeconds)));
    }

    [Fact]
    public void Evaluate_BadQuality_DoesNotRaise()
    {
        var evaluator = new AlarmEvaluator();
        AlarmDefinition definition = CreateCushionLowAlarm();

        evaluator.Evaluate(Snapshot(definition, Cushion(2.5, DataQuality.Bad)), At(0));

        Assert.Empty(evaluator.Evaluate(Snapshot(definition, Cushion(2.5, DataQuality.Bad)), At(DelaySeconds * 2)));
    }

    [Fact]
    public void Evaluate_BadQualityDuringDelay_DoesNotRestartDelay()
    {
        var evaluator = new AlarmEvaluator();
        AlarmDefinition definition = CreateCushionLowAlarm();

        // Kısa bir iletişim kopması sürmekte olan koşulu baştan saydırmamalı.
        evaluator.Evaluate(Snapshot(definition, Cushion(2.5)), At(0));
        evaluator.Evaluate(Snapshot(definition, Cushion(2.5, DataQuality.Bad)), At(30));

        Assert.Single(evaluator.Evaluate(Snapshot(definition, Cushion(2.5)), At(DelaySeconds)));
    }

    [Fact]
    public void Evaluate_ActiveAlarmWithBadQuality_IsNotCleared()
    {
        var evaluator = new AlarmEvaluator();
        AlarmDefinition definition = CreateCushionLowAlarm();

        Assert.Empty(evaluator.Evaluate(
            Snapshot(definition, Cushion(4.0, DataQuality.Bad), ActiveAlarm(definition)),
            At(0)));
    }

    [Fact]
    public void Evaluate_ActiveAlarm_IsClearedOnlyAfterHysteresis()
    {
        var evaluator = new AlarmEvaluator();
        AlarmDefinition definition = CreateCushionLowAlarm();
        AlarmSnapshot activeAlarm = ActiveAlarm(definition);

        // Eşik 3 mm, deadband 0,5 mm: 3,2 mm henüz yeterli değil, 3,6 mm temizler.
        Assert.Empty(evaluator.Evaluate(Snapshot(definition, Cushion(3.2), activeAlarm), At(0)));

        AlarmAction action = Assert.Single(evaluator.Evaluate(Snapshot(definition, Cushion(3.6), activeAlarm), At(1)));
        Assert.Equal(AlarmActionKind.Clear, action.Kind);
        Assert.Equal(ActiveEventId, action.EventId);
    }

    [Fact]
    public void Evaluate_ActiveAlarmWhileConditionPersists_DoesNotRaiseAgain()
    {
        var evaluator = new AlarmEvaluator();
        AlarmDefinition definition = CreateCushionLowAlarm();
        AlarmSnapshot activeAlarm = ActiveAlarm(definition);

        evaluator.Evaluate(Snapshot(definition, Cushion(2.0), activeAlarm), At(0));

        Assert.Empty(evaluator.Evaluate(Snapshot(definition, Cushion(2.0), activeAlarm), At(DelaySeconds * 10)));
    }

    [Fact]
    public void Evaluate_DisabledDefinitionWithActiveAlarm_ClearsIt()
    {
        var evaluator = new AlarmEvaluator();
        AlarmDefinition definition = CreateCushionLowAlarm();
        definition.Disable();

        AlarmAction action = Assert.Single(
            evaluator.Evaluate(Snapshot(definition, Cushion(2.0), ActiveAlarm(definition)), At(0)));

        Assert.Equal(AlarmActionKind.Clear, action.Kind);
    }

    [Fact]
    public void Evaluate_DeviationAlarmOnTagWithoutTarget_DoesNothing()
    {
        var evaluator = new AlarmEvaluator();
        AlarmDefinition definition = AlarmDefinition.Create(
            "IMM01.Test",
            CushionTagId,
            AlarmCondition.DeviationFromTarget,
            threshold: 1,
            deadband: 0.2,
            delaySeconds: 0,
            AlarmPriority.Low,
            "Test",
            "Test aksiyonu");

        TagSnapshot tagWithoutLimits = Cushion(10) with { Limits = null };

        Assert.Empty(evaluator.Evaluate(Snapshot(definition, tagWithoutLimits), At(0)));
    }

    private static AlarmDefinition CreateCushionLowAlarm() =>
        AlarmDefinition.Create(
            "IMM01.CushionLow",
            CushionTagId,
            AlarmCondition.BelowThreshold,
            threshold: 3,
            deadband: 0.5,
            delaySeconds: DelaySeconds,
            AlarmPriority.High,
            "Yastık düşük",
            "Çek valfi kontrol et");

    private static TagSnapshot Cushion(double value, DataQuality quality = DataQuality.Good) =>
        new(
            CushionTagId,
            MachineId: 1,
            Name: LineTagNames.Cushion,
            Unit: "mm",
            Description: "Malzeme yastığı",
            DataType: TagDataType.Double,
            Limits: new LimitRange(3, 5, 8),
            Value: new TagValue(value, At(0), quality));

    private static AlarmSnapshot ActiveAlarm(AlarmDefinition definition) =>
        new(
            ActiveEventId,
            definition.Id,
            definition.Code,
            definition.TagId,
            MachineId: 1,
            definition.Priority,
            AlarmState.ActiveUnacknowledged,
            At(0),
            ValueAtRaise: 2.0,
            definition.Message,
            definition.OperatorAction);

    private static HmiSnapshot Snapshot(AlarmDefinition definition, TagSnapshot tag, AlarmSnapshot? activeAlarm = null) =>
        HmiSnapshot.Empty with
        {
            Connection = ConnectionStatus.Connected,
            Tags = [tag],
            Alarms = activeAlarm is null ? [] : [activeAlarm],
            AlarmDefinitions = [definition],
        };

    private static DateTime At(int seconds) =>
        new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);
}
