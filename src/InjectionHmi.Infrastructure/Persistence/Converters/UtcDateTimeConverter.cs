using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace InjectionHmi.Infrastructure.Persistence.Converters;

/// <summary>
/// Veritabanına UTC yazar; okunan değerleri DateTimeKind.Utc olarak işaretler.
/// SQL Server datetime2 tipi zaman dilimi bilgisi taşımadığı için bu dönüşüm gereklidir.
/// </summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
