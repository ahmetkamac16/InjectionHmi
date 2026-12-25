namespace InjectionHmi.Infrastructure.Tests.Support;

/// <summary>
/// Veritabanı testleri aynı test veritabanını paylaştığı için sırayla çalışır.
/// </summary>
[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "Database";
}
