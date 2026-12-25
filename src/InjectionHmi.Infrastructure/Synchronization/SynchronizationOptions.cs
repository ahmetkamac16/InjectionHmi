using InjectionHmi.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;

namespace InjectionHmi.Infrastructure.Synchronization;

/// <summary>
/// Eşzamanlama ayarları. appsettings.json içindeki "Synchronization" bölümünden okunur.
/// </summary>
internal sealed record SynchronizationOptions
{
    public const string SectionName = "Synchronization";
    public const int DefaultPollIntervalMilliseconds = 1000;
    public const int DefaultRetryIntervalMilliseconds = 5000;

    /// <summary>Veritabanının okunma aralığı.</summary>
    public TimeSpan PollInterval { get; init; } = TimeSpan.FromMilliseconds(DefaultPollIntervalMilliseconds);

    /// <summary>Bağlantı koptuğunda yeniden deneme aralığı.</summary>
    public TimeSpan RetryInterval { get; init; } = TimeSpan.FromMilliseconds(DefaultRetryIntervalMilliseconds);

    public static SynchronizationOptions FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        IConfigurationSection section = configuration.GetSection(SectionName);

        return new SynchronizationOptions
        {
            PollInterval = ConfigurationReader.ReadPositiveMilliseconds(
                section,
                "PollIntervalMilliseconds",
                DefaultPollIntervalMilliseconds),
            RetryInterval = ConfigurationReader.ReadPositiveMilliseconds(
                section,
                "RetryIntervalMilliseconds",
                DefaultRetryIntervalMilliseconds),
        };
    }
}
