using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;

namespace InjectionHmi.Core.Alarms;

/// <summary>
/// Alarm tanımlarını anlık değerlere göre değerlendirir ve yapılması gerekenleri döndürür.
/// Alarm disiplini kuralları burada uygulanır:
/// <list type="bullet">
/// <item>Gecikme: koşul, tanımdaki süre boyunca kesintisiz sürmeden alarm oluşmaz.</item>
/// <item>Histerezis: aktif alarm, değer eşikten deadband kadar geri dönmeden temizlenmez.</item>
/// <item>Güvenilmeyen veri: kalitesi Good olmayan değerle alarm oluşturulmaz ya da temizlenmez.
/// Karar yalnızca askıya alınır; gecikme sayacı sıfırlanmaz. Kısa bir iletişim kopması,
/// sürmekte olan bir alarm koşulunu baştan saydırmamalıdır.</item>
/// <item>Tek alarm: bir tanım için aynı anda yalnızca bir aktif alarm olur.</item>
/// </list>
/// Sınıf, gecikme sayaçlarını iki çağrı arasında hatırlar; tek bir döngü tarafından kullanılmalıdır.
/// </summary>
public sealed class AlarmEvaluator
{
    // Tanım Id'si → koşulun kesintisiz sağlanmaya başladığı an
    private readonly Dictionary<int, DateTime> _conditionStartedAt = [];

    public IReadOnlyList<AlarmAction> Evaluate(HmiSnapshot snapshot, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        Dictionary<int, AlarmSnapshot> activeAlarms = snapshot.Alarms
            .Where(alarm => alarm.IsActive)
            .GroupBy(alarm => alarm.DefinitionId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(alarm => alarm.RaisedAt).First());

        Dictionary<int, TagSnapshot> tagsById = snapshot.Tags.ToDictionary(tag => tag.Id);

        var actions = new List<AlarmAction>();

        foreach (AlarmDefinition definition in snapshot.AlarmDefinitions)
        {
            activeAlarms.TryGetValue(definition.Id, out AlarmSnapshot? activeAlarm);
            tagsById.TryGetValue(definition.TagId, out TagSnapshot? tag);

            AlarmAction? action = EvaluateDefinition(definition, tag, activeAlarm, nowUtc);

            if (action is not null)
            {
                actions.Add(action);
            }
        }

        return actions;
    }

    private AlarmAction? EvaluateDefinition(
        AlarmDefinition definition,
        TagSnapshot? tag,
        AlarmSnapshot? activeAlarm,
        DateTime nowUtc)
    {
        if (!definition.IsEnabled)
        {
            // Devre dışı bırakılan alarm aktifse temizlenir; yeni alarm oluşmaz.
            _conditionStartedAt.Remove(definition.Id);
            return activeAlarm is null
                ? null
                : AlarmAction.Clear(definition.Id, activeAlarm.EventId, activeAlarm.ValueAtRaise);
        }

        if (tag?.Value is not { IsGood: true } value)
        {
            // Güvenilmeyen veriyle karar verilmez; gecikme sayacına dokunulmaz.
            return null;
        }

        double? target = tag.Limits?.Target;

        if (definition.Condition == AlarmCondition.DeviationFromTarget && target is null)
        {
            // Hedefi olmayan tag'de sapma alarmı değerlendirilemez (tanım hatası).
            return null;
        }

        if (activeAlarm is not null)
        {
            _conditionStartedAt.Remove(definition.Id);
            return definition.IsClearedBy(value.Value, target)
                ? AlarmAction.Clear(definition.Id, activeAlarm.EventId, value.Value)
                : null;
        }

        if (!definition.IsTriggeredBy(value.Value, target))
        {
            _conditionStartedAt.Remove(definition.Id);
            return null;
        }

        _conditionStartedAt.TryAdd(definition.Id, nowUtc);

        if (nowUtc - _conditionStartedAt[definition.Id] < definition.Delay)
        {
            return null;
        }

        _conditionStartedAt.Remove(definition.Id);
        return AlarmAction.Raise(definition.Id, value.Value);
    }
}
