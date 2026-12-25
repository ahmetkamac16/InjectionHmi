using System.Data;
using InjectionHmi.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Synchronization;

/// <summary>
/// SQL Server Change Tracking sorguları. Hangi tabloların değiştiğini bulmak için
/// tablonun kendisini değil, çok daha küçük olan değişiklik kayıtlarını okur.
/// </summary>
internal sealed class ChangeTrackingReader(HmiDbContext context)
{
    public async Task<bool> IsEnabledAsync(CancellationToken cancellationToken)
    {
        long count = await context.Database
            .SqlQueryRaw<long>(
                "SELECT COUNT_BIG(*) AS [Value] FROM sys.change_tracking_databases WHERE database_id = DB_ID()")
            .SingleAsync(cancellationToken);

        return count > 0;
    }

    public async Task<long> GetCurrentVersionAsync(CancellationToken cancellationToken)
    {
        // Change Tracking kapalıysa fonksiyon NULL döner; -1 ile ayırt edilir.
        long version = await context.Database
            .SqlQueryRaw<long>("SELECT ISNULL(CHANGE_TRACKING_CURRENT_VERSION(), -1) AS [Value]")
            .SingleAsync(cancellationToken);

        if (version < 0)
        {
            throw new InvalidOperationException("Change tracking is not enabled on the database.");
        }

        return version;
    }

    /// <summary>
    /// Değişiklik kayıtları bu sürümden eskiyse temizlenmiştir; tam yeniden yükleme gerekir.
    /// </summary>
    public async Task<long> GetMinimumValidVersionAsync(CancellationToken cancellationToken)
    {
        return await context.Database
            .SqlQueryRaw<long>(
                "SELECT ISNULL(MAX(CHANGE_TRACKING_MIN_VALID_VERSION(object_id)), 0) AS [Value] " +
                "FROM sys.change_tracking_tables")
            .SingleAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<string>> GetChangedTablesAsync(
        long sinceVersion,
        CancellationToken cancellationToken)
    {
        // Tablo adları parametre olamaz; yalnızca TrackedTables'taki sabit adlar kullanılır.
        string sql = string.Join(
            " UNION ALL ",
            TrackedTables.All.Select(table =>
                "SELECT N'" + table + "' AS [Value] WHERE EXISTS " +
                "(SELECT 1 FROM CHANGETABLE(CHANGES [dbo].[" + table + "], @sinceVersion) AS [c])"));

        var sinceVersionParameter = new SqlParameter("@sinceVersion", SqlDbType.BigInt) { Value = sinceVersion };

        List<string> changedTables = await context.Database
            .SqlQueryRaw<string>(sql, sinceVersionParameter)
            .ToListAsync(cancellationToken);

        return changedTables.ToHashSet(StringComparer.Ordinal);
    }
}
