using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يعيد نوع UTC إلى كل وقت يُقرأ من قاعدة البيانات؛ يسجّله كل DbContext مرة واحدة لجميع الأوقات.
/// </summary>
/// <remarks>
/// SQL Server datetime2 does not store the kind, and every stored timestamp is UTC. The stored value is unchanged:
/// Domain already rejects a timestamp that is not UTC.
/// </remarks>
public sealed class UtcDateTimeConverter()
    : ValueConverter<DateTime, DateTime>(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
