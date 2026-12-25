using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace InjectionHmi.Infrastructure.Configuration;

/// <summary>
/// appsettings.json değerlerini doğrulayarak okur. Değer yoksa varsayılan kullanılır;
/// değer geçersizse uygulama açılırken anlaşılır bir hata verilir.
/// </summary>
internal static class ConfigurationReader
{
    public static TimeSpan ReadPositiveMilliseconds(IConfigurationSection section, string key, int defaultValue)
    {
        int milliseconds = ReadInt32(section, key, defaultValue);

        if (milliseconds <= 0)
        {
            throw InvalidValue(section, key, "a positive integer (milliseconds)");
        }

        return TimeSpan.FromMilliseconds(milliseconds);
    }

    public static int ReadInt32(IConfigurationSection section, string key, int defaultValue)
    {
        string? rawValue = section[key];

        if (rawValue is null)
        {
            return defaultValue;
        }

        if (!int.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            throw InvalidValue(section, key, "an integer");
        }

        return value;
    }

    public static double ReadDouble(IConfigurationSection section, string key, double defaultValue)
    {
        string? rawValue = section[key];

        if (rawValue is null)
        {
            return defaultValue;
        }

        if (!double.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
        {
            throw InvalidValue(section, key, "a number");
        }

        return value;
    }

    public static bool ReadBoolean(IConfigurationSection section, string key, bool defaultValue)
    {
        string? rawValue = section[key];

        if (rawValue is null)
        {
            return defaultValue;
        }

        if (!bool.TryParse(rawValue, out bool value))
        {
            throw InvalidValue(section, key, "true or false");
        }

        return value;
    }

    private static InvalidOperationException InvalidValue(IConfigurationSection section, string key, string expected) =>
        new($"Configuration value '{section.Path}:{key}' must be {expected}.");
}
