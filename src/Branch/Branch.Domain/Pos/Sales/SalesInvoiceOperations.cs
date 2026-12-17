using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales;

/// <summary>
/// نوع عملية طباعة الفاتورة الأصلية أو إعادة إصدار نسخة منها.
/// </summary>
public enum InvoicePrintType : byte { Original = 1, Reprint = 2 }

/// <summary>
/// سجل محاولة إصدار رقم فاتورة لسنة عمل محلية.
/// </summary>
public sealed class InvoiceSequence : AggregateRoot
{
    private InvoiceSequence() { }
    public int SequenceYear { get; private set; }
    public long LastIssuedNumber { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public static InvoiceSequence Create(int year, DateTime atUtc) { if (year < 2000 || year > 9999) throw new ArgumentOutOfRangeException(nameof(year)); Utc(atUtc); return new() { SequenceYear = year, UpdatedAtUtc = atUtc }; }
    public long Allocate(DateTime atUtc) { Utc(atUtc); if (atUtc < UpdatedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); LastIssuedNumber = checked(LastIssuedNumber + 1); UpdatedAtUtc = atUtc; return LastIssuedNumber; }
    private static void Utc(DateTime value) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(value)); }
}

/// <summary>
/// تكلفة إصدار مخزون فعلية من دفعة محددة لبند فاتورة بيع.
/// </summary>
public sealed class SalesInvoiceBatchIssue : EntityBase
{
    private SalesInvoiceBatchIssue() { }
    public Guid SalesInvoiceLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public Guid InventoryBatchId { get; private set; }
    public decimal QuantityIssued { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public decimal CostAmount { get; private set; }
    internal static SalesInvoiceBatchIssue Create(Guid lineId, Guid productId, Guid unitId, Guid batchId, decimal quantity, decimal unitCost)
    { if (lineId == Guid.Empty || productId == Guid.Empty || unitId == Guid.Empty || batchId == Guid.Empty) throw new ArgumentException("Line, product, unit and batch identities are required."); if (quantity <= 0 || unitCost < 0) throw new ArgumentOutOfRangeException(nameof(quantity)); return new() { SalesInvoiceLineId = lineId, ProductId = productId, ProductUnitId = unitId, InventoryBatchId = batchId, QuantityIssued = quantity, UnitCostSnapshot = unitCost, CostAmount = quantity * unitCost }; }
}

/// <summary>
/// تكلفة صرف مكونات فعلية لاستهلاك بند منتج مركب.
/// </summary>
public sealed class CompositeSaleComponentIssue : EntityBase
{
    private CompositeSaleComponentIssue() { }
    public Guid SalesInvoiceLineId { get; private set; }
    public Guid ComponentProductId { get; private set; }
    public Guid ComponentProductUnitId { get; private set; }
    public Guid InventoryBatchId { get; private set; }
    public decimal QuantityConsumed { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public decimal CostAmount { get; private set; }
    internal static CompositeSaleComponentIssue Create(Guid lineId, Guid productId, Guid unitId, Guid batchId, decimal quantity, decimal unitCost)
    { if (lineId == Guid.Empty || productId == Guid.Empty || unitId == Guid.Empty || batchId == Guid.Empty) throw new ArgumentException("Line and component batch identities are required."); if (quantity <= 0 || unitCost < 0) throw new ArgumentOutOfRangeException(nameof(quantity)); return new() { SalesInvoiceLineId = lineId, ComponentProductId = productId, ComponentProductUnitId = unitId, InventoryBatchId = batchId, QuantityConsumed = quantity, UnitCostSnapshot = unitCost, CostAmount = quantity * unitCost }; }
}

/// <summary>
/// تاريخ طباعة أو إعادة طباعة فاتورة مرتبطة بالنسخة التاريخية نفسها.
/// </summary>
public sealed class InvoicePrintRecord : EntityBase
{
    private InvoicePrintRecord() { }
    public Guid SalesInvoiceId { get; private set; }
    public Guid PrintedByEmployeeId { get; private set; }
    public DateTime PrintedAtUtc { get; private set; }
    public InvoicePrintType Type { get; private set; }
    public int CopySequence { get; private set; }
    public Guid? DeviceId { get; private set; }
    internal static InvoicePrintRecord Create(Guid invoiceId, Guid employeeId, DateTime atUtc, InvoicePrintType type, int sequence, Guid? deviceId)
    { if (invoiceId == Guid.Empty || employeeId == Guid.Empty || deviceId == Guid.Empty) throw new ArgumentException("Optional and required print identities cannot be empty."); Utc(atUtc); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); if (sequence <= 0) throw new ArgumentOutOfRangeException(nameof(sequence)); return new() { SalesInvoiceId = invoiceId, PrintedByEmployeeId = employeeId, PrintedAtUtc = atUtc, Type = type, CopySequence = sequence, DeviceId = deviceId }; }
    private static void Utc(DateTime value) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(value)); }
}
