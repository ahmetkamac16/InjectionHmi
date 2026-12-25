using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InjectionHmi.Infrastructure.Persistence;

/// <summary>
/// Yalnızca "dotnet ef" komutları (migration oluşturma, veritabanı güncelleme) için kullanılır.
/// Varsayılan olarak yerel LocalDB'ye bağlanır; farklı bir sunucu için
/// INJECTIONHMI_CONNECTION ortam değişkeni tanımlanabilir.
/// </summary>
internal sealed class HmiDbContextDesignTimeFactory : IDesignTimeDbContextFactory<HmiDbContext>
{
    private const string ConnectionEnvironmentVariable = "INJECTIONHMI_CONNECTION";

    private const string DefaultLocalDbConnection =
        "Server=(localdb)\\MSSQLLocalDB;Database=InjectionHmi;Trusted_Connection=True;TrustServerCertificate=True";

    public HmiDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable)
            ?? DefaultLocalDbConnection;

        DbContextOptions<HmiDbContext> options = new DbContextOptionsBuilder<HmiDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new HmiDbContext(options);
    }
}
