using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Synchronization;

public static class SynchronizationErrors
{
    public static readonly Error DatabaseUnavailable = new(
        "Database.Unavailable",
        "The database cannot be reached.");

    public static readonly Error PendingMigrations = new(
        "Database.PendingMigrations",
        "The database schema is not up to date.");

    public static readonly Error ChangeTrackingDisabled = new(
        "Database.ChangeTrackingDisabled",
        "Change tracking is not enabled on the database.");
}
