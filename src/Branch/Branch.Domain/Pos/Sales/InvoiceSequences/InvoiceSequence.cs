using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.InvoiceSequences;

/// <summary>
/// سجل محاولة إصدار رقم فاتورة لسنة عمل محلية.
/// </summary>
public sealed class InvoiceSequence : AggregateRoot
{
    private InvoiceSequence() { }
    public int SequenceYear { get; private set; }
    public long LastIssuedNumber { get; private set; }
    public static InvoiceSequence Create(int year, DateTime atUtc) { if (year < 2000 || year > 9999) throw new ArgumentOutOfRangeException(nameof(year)); EnsureUtc(atUtc); return new() { SequenceYear = year, UpdatedAtUtc = atUtc }; }
    public long Allocate(DateTime atUtc) { EnsureUtc(atUtc); if (atUtc < UpdatedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); LastIssuedNumber = checked(LastIssuedNumber + 1); UpdatedAtUtc = atUtc; return LastIssuedNumber; }
    private static void EnsureUtc(DateTime value) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(value)); }
}
