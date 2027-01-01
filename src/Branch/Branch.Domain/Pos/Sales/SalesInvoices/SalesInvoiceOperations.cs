using Branch.Domain.Inventory.InventoryBatches;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.SalesInvoices;

/// <summary>
/// نوع عملية طباعة الفاتورة الأصلية أو إعادة إصدار نسخة منها.
/// </summary>
public enum InvoicePrintType : byte { Original = 1, Reprint = 2 }

/// <summary>
/// تكلفة إصدار مخزون فعلية من دفعة محددة لبند فاتورة بيع.
/// </summary>
public sealed class SalesInvoiceBatchIssue : EntityBase
{
    private SalesInvoiceBatchIssue() { }
    public Guid SalesInvoiceId { get; private set; }
    public Guid SalesInvoiceLineId { get; private set; }
    public Guid ProductId { get; private set; }
    /// <summary>The inventory base unit, in which the quantity and the cost are given.</summary>
    public Guid ProductUnitId { get; private set; }
    public Guid InventoryBatchId { get; private set; }
    public decimal QuantityIssued { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public decimal CostAmount { get; private set; }
    internal static SalesInvoiceBatchIssue Create(Guid invoiceId, Guid lineId, InventoryBatch batch, decimal quantity)
    {
        if (invoiceId == Guid.Empty || lineId == Guid.Empty) throw new ArgumentException("Invoice and line identities are required.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        return new() { SalesInvoiceId = invoiceId, SalesInvoiceLineId = lineId, ProductId = batch.ProductId, ProductUnitId = batch.ProductUnitId, InventoryBatchId = batch.Id, QuantityIssued = quantity, UnitCostSnapshot = batch.UnitCost, CostAmount = quantity * batch.UnitCost };
    }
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
    { if (invoiceId == Guid.Empty || employeeId == Guid.Empty || deviceId == Guid.Empty) throw new ArgumentException("Optional and required print identities cannot be empty."); EnsureUtc(atUtc); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); if (sequence <= 0) throw new ArgumentOutOfRangeException(nameof(sequence)); return new() { SalesInvoiceId = invoiceId, PrintedByEmployeeId = employeeId, PrintedAtUtc = atUtc, Type = type, CopySequence = sequence, DeviceId = deviceId }; }
    private static void EnsureUtc(DateTime value) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(value)); }
}
