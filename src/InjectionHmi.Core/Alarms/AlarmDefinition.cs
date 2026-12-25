namespace InjectionHmi.Core.Alarms;

/// <summary>
/// Alarm listesindeki bir alarmın tanımı: koşul, öncelik ve operatör aksiyonu.
/// Alarm disiplini gereği her alarmın tanımlı bir operatör aksiyonu olmak zorundadır.
/// </summary>
public sealed class AlarmDefinition
{
    // EF Core için
    private AlarmDefinition()
    {
    }

    public int Id { get; private set; }

    /// <summary>Alarm kodu, örn. "IMM01.CushionLow".</summary>
    public string Code { get; private set; } = string.Empty;

    public int TagId { get; private set; }

    public AlarmCondition Condition { get; private set; }

    /// <summary>
    /// Eşik değeri. DeviationFromTarget koşulunda hedeften izin verilen en büyük sapmadır.
    /// </summary>
    public double Threshold { get; private set; }

    /// <summary>Histerezis: alarmın temizlenmesi için eşikten bu kadar geri dönülmelidir.</summary>
    public double Deadband { get; private set; }

    /// <summary>Koşulun alarm oluşmadan önce kesintisiz sürmesi gereken süre.</summary>
    public int DelaySeconds { get; private set; }

    public AlarmPriority Priority { get; private set; }

    /// <summary>Operatöre gösterilen alarm metni.</summary>
    public string Message { get; private set; } = string.Empty;

    /// <summary>Operatörün yapması gereken aksiyon.</summary>
    public string OperatorAction { get; private set; } = string.Empty;

    public bool IsEnabled { get; private set; }

    public TimeSpan Delay => TimeSpan.FromSeconds(DelaySeconds);

    public static AlarmDefinition Create(
        string code,
        int tagId,
        AlarmCondition condition,
        double threshold,
        double deadband,
        int delaySeconds,
        AlarmPriority priority,
        string message,
        string operatorAction)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tagId);
        ArgumentOutOfRangeException.ThrowIfNegative(deadband);
        ArgumentOutOfRangeException.ThrowIfNegative(delaySeconds);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(operatorAction);

        if (!Enum.IsDefined(condition))
        {
            throw new ArgumentOutOfRangeException(nameof(condition));
        }

        if (!Enum.IsDefined(priority))
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }

        if (condition == AlarmCondition.DeviationFromTarget && deadband >= threshold)
        {
            // Aksi halde sapma hiçbir zaman temizlenme bölgesine giremez.
            throw new ArgumentOutOfRangeException(
                nameof(deadband),
                "For deviation alarms the deadband must be smaller than the threshold.");
        }

        return new AlarmDefinition
        {
            Code = code,
            TagId = tagId,
            Condition = condition,
            Threshold = threshold,
            Deadband = deadband,
            DelaySeconds = delaySeconds,
            Priority = priority,
            Message = message,
            OperatorAction = operatorAction,
            IsEnabled = true,
        };
    }

    public void Enable() => IsEnabled = true;

    public void Disable() => IsEnabled = false;

    /// <summary>Değer alarm koşulunu sağlıyor mu?</summary>
    /// <param name="targetValue">Yalnızca DeviationFromTarget koşulu için gereklidir.</param>
    public bool IsTriggeredBy(double value, double? targetValue = null)
    {
        return Condition switch
        {
            AlarmCondition.AboveThreshold => value > Threshold,
            AlarmCondition.BelowThreshold => value < Threshold,
            AlarmCondition.DeviationFromTarget => Math.Abs(value - RequireTarget(targetValue)) > Threshold,
            _ => throw new InvalidOperationException($"Unsupported alarm condition: {Condition}."),
        };
    }

    /// <summary>Değer, histerezis dahil, temizlenme bölgesine döndü mü?</summary>
    /// <param name="targetValue">Yalnızca DeviationFromTarget koşulu için gereklidir.</param>
    public bool IsClearedBy(double value, double? targetValue = null)
    {
        return Condition switch
        {
            AlarmCondition.AboveThreshold => value <= Threshold - Deadband,
            AlarmCondition.BelowThreshold => value >= Threshold + Deadband,
            AlarmCondition.DeviationFromTarget =>
                Math.Abs(value - RequireTarget(targetValue)) <= Threshold - Deadband,
            _ => throw new InvalidOperationException($"Unsupported alarm condition: {Condition}."),
        };
    }

    private double RequireTarget(double? targetValue)
    {
        if (targetValue is null)
        {
            throw new InvalidOperationException(
                $"Alarm '{Code}' compares against the tag target, but the tag has no target value.");
        }

        return targetValue.Value;
    }
}
