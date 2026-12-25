using Microsoft.Extensions.Configuration;

namespace InjectionHmi.Infrastructure.Configuration;

/// <summary>
/// Tesis ayarları. appsettings.json içindeki "Plant" bölümünden okunur.
/// Vardiya saatleri bu saat dilimine göre yorumlanır.
/// </summary>
internal sealed record PlantOptions(TimeZoneInfo TimeZone)
{
    public const string SectionName = "Plant";
    public const string DefaultTimeZoneId = "Europe/Istanbul";

    public static PlantOptions FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        string timeZoneId = configuration.GetSection(SectionName)["TimeZone"] ?? DefaultTimeZoneId;

        try
        {
            return new PlantOptions(TimeZoneInfo.FindSystemTimeZoneById(timeZoneId));
        }
        catch (TimeZoneNotFoundException exception)
        {
            throw new InvalidOperationException(
                $"Configuration value '{SectionName}:TimeZone' ('{timeZoneId}') is not a known time zone.",
                exception);
        }
    }
}
