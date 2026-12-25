using InjectionHmi.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;

namespace InjectionHmi.Infrastructure.Alarms;

/// <summary>
/// Alarm motoru ayarları. appsettings.json içindeki "Alarms" bölümünden okunur.
/// </summary>
internal sealed record AlarmMonitorOptions
{
    public const string SectionName = "Alarms";
    public const int DefaultEvaluationIntervalMilliseconds = 1000;
    public const int DefaultRetryIntervalMilliseconds = 5000;

    public TimeSpan EvaluationInterval { get; init; } =
        TimeSpan.FromMilliseconds(DefaultEvaluationIntervalMilliseconds);

    public TimeSpan RetryInterval { get; init; } = TimeSpan.FromMilliseconds(DefaultRetryIntervalMilliseconds);

    public static AlarmMonitorOptions FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        IConfigurationSection section = configuration.GetSection(SectionName);

        return new AlarmMonitorOptions
        {
            EvaluationInterval = ConfigurationReader.ReadPositiveMilliseconds(
                section,
                "EvaluationIntervalMilliseconds",
                DefaultEvaluationIntervalMilliseconds),
            RetryInterval = ConfigurationReader.ReadPositiveMilliseconds(
                section,
                "RetryIntervalMilliseconds",
                DefaultRetryIntervalMilliseconds),
        };
    }
}
