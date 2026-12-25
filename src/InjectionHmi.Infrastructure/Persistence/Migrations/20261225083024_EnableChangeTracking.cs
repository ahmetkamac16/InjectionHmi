using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InjectionHmi.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// SQL Server Change Tracking'i açar. Uygulama, veritabanında dışarıdan (örn. SSMS)
    /// yapılan değişiklikleri bu sayede algılar. EF bu SQL'i üretemediği için elle yazılmıştır.
    /// TagHistory yalnızca ekleme yapılan büyük bir tablo olduğu için takip edilmez.
    /// </summary>
    public partial class EnableChangeTracking : Migration
    {
        private static readonly string[] _trackedTables =
        [
            "Machines",
            "MachineStateLogs",
            "Tags",
            "TagCurrentValues",
            "AlarmDefinitions",
            "AlarmEvents",
            "ProductionCycles",
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ALTER DATABASE bir transaction içinde çalıştırılamaz.
            migrationBuilder.Sql(
                "ALTER DATABASE CURRENT SET CHANGE_TRACKING = ON (CHANGE_RETENTION = 2 DAYS, AUTO_CLEANUP = ON);",
                suppressTransaction: true);

            foreach (string table in _trackedTables)
            {
                migrationBuilder.Sql($"ALTER TABLE [{table}] ENABLE CHANGE_TRACKING WITH (TRACK_COLUMNS_UPDATED = OFF);");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Veritabanı seviyesinde kapatmadan önce tüm tablolarda kapatılmalıdır.
            foreach (string table in _trackedTables)
            {
                migrationBuilder.Sql($"ALTER TABLE [{table}] DISABLE CHANGE_TRACKING;");
            }

            migrationBuilder.Sql(
                "ALTER DATABASE CURRENT SET CHANGE_TRACKING = OFF;",
                suppressTransaction: true);
        }
    }
}
