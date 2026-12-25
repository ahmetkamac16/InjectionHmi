using System.Globalization;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Tags;
using InjectionHmi.WinForms.Localization;

namespace InjectionHmi.WinForms.Theme;

/// <summary>
/// Sayıların arayüzdeki biçimi (Türkçe: ondalık ayırıcı virgül).
/// </summary>
internal static class ValueFormatter
{
    // Hedefi bu değerden büyük olan tag'ler (örn. basınç) ondalıksız gösterilir.
    private const double WholeNumberThreshold = 500;

    private static readonly CultureInfo _culture = CultureInfo.GetCultureInfo("tr-TR");

    public static int GetDecimals(TagSnapshot tag)
    {
        ArgumentNullException.ThrowIfNull(tag);

        if (tag.DataType is TagDataType.Int32 or TagDataType.UInt32 or TagDataType.Boolean)
        {
            return 0;
        }

        double magnitude = Math.Abs(tag.Limits?.Target ?? tag.Value?.Value ?? 0);
        return magnitude >= WholeNumberThreshold ? 0 : 1;
    }

    public static string FormatNumber(double value, int decimals) =>
        value.ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), _culture);

    public static string FormatWithUnit(double value, int decimals, string unit) =>
        string.IsNullOrEmpty(unit) ? FormatNumber(value, decimals) : $"{FormatNumber(value, decimals)} {unit}";

    /// <summary>Değer, birim ve gerekirse kalite işareti: "61,8 °C", "61,8 °C ?" ya da "—".</summary>
    public static string FormatTagValue(TagSnapshot tag)
    {
        ArgumentNullException.ThrowIfNull(tag);

        if (tag.Value is not { } value)
        {
            return UiText.NoValue;
        }

        string text = FormatWithUnit(value.Value, GetDecimals(tag), tag.Unit);
        return value.IsGood ? text : $"{text} {UiText.UncertainValueMark}";
    }

    /// <summary>Sınır aralığı: "(55,0–65,0)", "(≤ −30,0)" ya da "(≥ 3,0)".</summary>
    public static string FormatLimits(LimitRange limits, int decimals)
    {
        ArgumentNullException.ThrowIfNull(limits);

        return (limits.LowLimit, limits.HighLimit) switch
        {
            ({ } low, { } high) => $"({FormatNumber(low, decimals)}–{FormatNumber(high, decimals)})",
            (null, { } high) => $"(≤ {FormatNumber(high, decimals)})",
            ({ } low, null) => $"(≥ {FormatNumber(low, decimals)})",
            _ => string.Empty,
        };
    }

    public static string FormatCount(long count) => count.ToString("N0", _culture);

    public static string FormatPercent(double ratio) => ratio.ToString("P1", _culture);

    public static string FormatLocalTime(DateTime utc) => utc.ToLocalTime().ToString("HH:mm:ss", _culture);

    public static string FormatShortLocalTime(DateTime utc) => utc.ToLocalTime().ToString("HH:mm", _culture);
}
