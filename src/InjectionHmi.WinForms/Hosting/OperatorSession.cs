namespace InjectionHmi.WinForms.Hosting;

/// <summary>
/// Ekranı kullanan operatör. Alarm onaylarında kaydedilir. Ad appsettings.json içindeki
/// "Operator:Name" değerinden gelir ve sentetiktir (gerçek kişi adı yazılmaz).
/// </summary>
internal sealed class OperatorSession(string operatorName)
{
    public const string DefaultOperatorName = "Operator01";

    public string OperatorName { get; } = string.IsNullOrWhiteSpace(operatorName) ? DefaultOperatorName : operatorName;
}
