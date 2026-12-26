using InjectionHmi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Tests.Support;

/// <summary>
/// Testler için ayrı bir LocalDB veritabanı (InjectionHmi_Test) hazırlar.
/// Uygulamanın kendi veritabanına (InjectionHmi) dokunmaz. Her test çalıştırmasında
/// test veritabanı silinip migration'larla (ana veri dahil) yeniden oluşturulur.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private const string ConnectionEnvironmentVariable = "INJECTIONHMI_TEST_CONNECTION";

    private const string DefaultConnection =
        "Server=(localdb)\\MSSQLLocalDB;Database=InjectionHmi_Test;Trusted_Connection=True;TrustServerCertificate=True";

    public IDbContextFactory<HmiDbContext> ContextFactory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        string connectionString = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable)
            ?? DefaultConnection;

        DbContextOptions<HmiDbContext> options = new DbContextOptionsBuilder<HmiDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        ContextFactory = new TestDbContextFactory(options);

        await using HmiDbContext context = ContextFactory.CreateDbContext();
        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>
    /// Proses verisini temizler ve makineleri başlangıç durumuna döndürür; ana veri korunur.
    /// </summary>
    public async Task ResetProcessDataAsync()
    {
        await using HmiDbContext context = ContextFactory.CreateDbContext();

        await context.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM [AlarmEvents];
            DELETE FROM [TagHistory];
            DELETE FROM [TagCurrentValues];
            DELETE FROM [ProductionCycles];
            DELETE FROM [ManualScrapEntries];
            DELETE FROM [WorkOrders];
            DELETE FROM [DowntimeEvents];
            DELETE FROM [MachineStateLogs];
            DELETE FROM [Users];
            UPDATE [Machines] SET [State] = N'Unknown', [StateChangedAt] = '2026-01-01T00:00:00';
            """);
    }

    private sealed class TestDbContextFactory(DbContextOptions<HmiDbContext> options) : IDbContextFactory<HmiDbContext>
    {
        public HmiDbContext CreateDbContext() => new(options);
    }
}
