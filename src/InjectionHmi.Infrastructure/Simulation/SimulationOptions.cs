using InjectionHmi.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;

namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Simülasyon ayarları. appsettings.json içindeki "Simulation" bölümünden okunur.
/// </summary>
internal sealed record SimulationOptions
{
    public const string SectionName = "Simulation";
    public const int DefaultTickIntervalMilliseconds = 1000;
    public const int DefaultRetryIntervalMilliseconds = 5000;
    public const int DefaultRandomSeed = 42;
    public const double DefaultTimeScale = 1;
    public const double MaxTimeScale = 100;

    /// <summary>false ise simülatör hiç veri yazmaz; veriler yalnızca veritabanından gelir.</summary>
    public bool Enabled { get; init; } = true;

    public TimeSpan TickInterval { get; init; } = TimeSpan.FromMilliseconds(DefaultTickIntervalMilliseconds);

    public TimeSpan RetryInterval { get; init; } = TimeSpan.FromMilliseconds(DefaultRetryIntervalMilliseconds);

    /// <summary>Sabit tohum: demo her çalıştırmada aynı şekilde akar.</summary>
    public int RandomSeed { get; init; } = DefaultRandomSeed;

    public double TimeScale { get; init; } = DefaultTimeScale;

    public static SimulationOptions FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        IConfigurationSection section = configuration.GetSection(SectionName);

        double timeScale = ConfigurationReader.ReadDouble(section, "TimeScale", DefaultTimeScale);

        if (!IsValidTimeScale(timeScale))
        {
            throw new InvalidOperationException(
                $"Configuration value '{SectionName}:TimeScale' must be greater than 0 and at most {MaxTimeScale}.");
        }

        return new SimulationOptions
        {
            Enabled = ConfigurationReader.ReadBoolean(section, "Enabled", defaultValue: true),
            TickInterval = ConfigurationReader.ReadPositiveMilliseconds(
                section,
                "TickIntervalMilliseconds",
                DefaultTickIntervalMilliseconds),
            RetryInterval = ConfigurationReader.ReadPositiveMilliseconds(
                section,
                "RetryIntervalMilliseconds",
                DefaultRetryIntervalMilliseconds),
            RandomSeed = ConfigurationReader.ReadInt32(section, "RandomSeed", DefaultRandomSeed),
            TimeScale = timeScale,
        };
    }

    public static bool IsValidTimeScale(double timeScale) => timeScale > 0 && timeScale <= MaxTimeScale;
}
