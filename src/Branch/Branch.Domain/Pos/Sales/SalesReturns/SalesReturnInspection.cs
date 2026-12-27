using Branch.Domain.Pos.Sales.SalesInvoices;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.SalesReturns;

/// <summary>
/// نتائج فحص الجزء المرتجع بعد استلامه في الفرع.
/// </summary>
public enum SalesReturnInspectionOutcome : byte { Sellable = 1, QuarantineOrReview = 2, DamagedOrExpired = 3 }
/// <summary>
/// مآلات كمية مرتجع بعد نتيجة الفحص.
/// </summary>
public enum SalesReturnDispositionType : byte { ReturnToSellableStock = 1, Quarantine = 2, AwaitCentralDisposalApproval = 3 }

/// <summary>
/// فحص موثق لكمية من سطر مرتجع دون تقرير إعادتها للمخزون تلقائياً.
/// </summary>
public sealed class SalesReturnInspection : EntityBase
{
    private SalesReturnInspection() { }
    public Guid SalesReturnLineId { get; private set; }
    public decimal InspectedQuantity { get; private set; }
    public SalesReturnInspectionOutcome Outcome { get; private set; }
    public string? Notes { get; private set; }
    public Guid InspectedByEmployeeId { get; private set; }
    public DateTime InspectedAtUtc { get; private set; }
    internal static SalesReturnInspection Create(Guid lineId, decimal quantity, SalesReturnInspectionOutcome outcome, string? notes, Guid employee, DateTime atUtc)
    { if (lineId == Guid.Empty || employee == Guid.Empty) throw new ArgumentException("Return line and inspector identities are required."); if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity)); if (!Enum.IsDefined(outcome)) throw new ArgumentOutOfRangeException(nameof(outcome)); if (notes?.Length > 1000) throw new ArgumentOutOfRangeException(nameof(notes)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { SalesReturnLineId = lineId, InspectedQuantity = quantity, Outcome = outcome, Notes = notes, InspectedByEmployeeId = employee, InspectedAtUtc = atUtc }; }
}

/// <summary>
/// قرار مآل تنفيذي لكمية مفحوصة مع مرجع أثر المخزون أو العزل عند وجوده.
/// </summary>
public sealed class SalesReturnDisposition : EntityBase
{
    private SalesReturnDisposition() { }
    public Guid SalesReturnLineId { get; private set; }
    public Guid InspectionId { get; private set; }
    public SalesReturnDispositionType Type { get; private set; }
    public decimal Quantity { get; private set; }
    public Guid? InventoryMovementId { get; private set; }
    public Guid? InventoryQuarantineId { get; private set; }
    public Guid? InventoryDisposalRequestId { get; private set; }
    public Guid DecidedByEmployeeId { get; private set; }
    public DateTime DispositionAtUtc { get; private set; }
    internal static SalesReturnDisposition Create(SalesReturnInspection inspection, SalesReturnDispositionType type, decimal quantity, Guid employee, DateTime atUtc, Guid? movementId, Guid? quarantineId, Guid? disposalRequestId)
    { ArgumentNullException.ThrowIfNull(inspection); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); if (quantity <= 0 || employee == Guid.Empty) throw new ArgumentOutOfRangeException(nameof(quantity)); if (atUtc.Kind != DateTimeKind.Utc || atUtc < inspection.InspectedAtUtc) throw new ArgumentException("Disposition timestamp must follow inspection.", nameof(atUtc)); if (movementId == Guid.Empty || quarantineId == Guid.Empty || disposalRequestId == Guid.Empty) throw new ArgumentException("Optional inventory identities cannot be empty."); if (type == SalesReturnDispositionType.ReturnToSellableStock && (inspection.Outcome != SalesReturnInspectionOutcome.Sellable || !movementId.HasValue)) throw new InvalidOperationException("Sellable disposition requires a sellable inspection and a posted stock movement."); if (type == SalesReturnDispositionType.Quarantine && (inspection.Outcome == SalesReturnInspectionOutcome.Sellable || !quarantineId.HasValue)) throw new InvalidOperationException("Quarantine disposition requires an isolated inspection and quarantine record."); if (type == SalesReturnDispositionType.AwaitCentralDisposalApproval && (inspection.Outcome != SalesReturnInspectionOutcome.DamagedOrExpired || !disposalRequestId.HasValue)) throw new InvalidOperationException("Disposal approval requires damaged/expired goods and a submitted request."); return new() { SalesReturnLineId = inspection.SalesReturnLineId, InspectionId = inspection.Id, Type = type, Quantity = quantity, DecidedByEmployeeId = employee, DispositionAtUtc = atUtc, InventoryMovementId = movementId, InventoryQuarantineId = quarantineId, InventoryDisposalRequestId = disposalRequestId }; }
}

/// <summary>
/// رابط بين مرتجع فاتورة أصلية وفاتورة بديلة مستقلة في عملية استبدال.
/// </summary>
public sealed class ExchangeLink : EntityBase
{
    private ExchangeLink() { }
    public Guid SalesReturnId { get; private set; }
    public Guid ReplacementSalesInvoiceId { get; private set; }
    public DateTime LinkedAtUtc { get; private set; }
    public Guid LinkedByEmployeeId { get; private set; }
    public decimal PriceDifferenceAmount { get; private set; }
    internal static ExchangeLink Create(Guid returnId, Guid replacementInvoiceId, DateTime atUtc, Guid employee, decimal difference)
    { if (returnId == Guid.Empty || replacementInvoiceId == Guid.Empty || employee == Guid.Empty) throw new ArgumentException("Return, replacement invoice and employee identities are required."); if (difference < 0) throw new ArgumentOutOfRangeException(nameof(difference)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { SalesReturnId = returnId, ReplacementSalesInvoiceId = replacementInvoiceId, LinkedAtUtc = atUtc, LinkedByEmployeeId = employee, PriceDifferenceAmount = difference }; }
}

/// <summary>
/// تخصيص جزء مرتجع إلى دفعة الصرف الأصلية مع الاحتفاظ بتكلفتها التاريخية.
/// </summary>
public sealed class SalesReturnBatchAllocation : EntityBase
{
    private SalesReturnBatchAllocation() { }
    public Guid SalesReturnLineId { get; private set; }
    public Guid SalesInvoiceBatchIssueId { get; private set; }
    public Guid OriginalSalesInvoiceLineId { get; private set; }
    public decimal ReturnedQuantity { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public decimal CostAmount { get; private set; }
    internal static SalesReturnBatchAllocation Create(SalesReturnLine line, SalesInvoiceBatchIssue issue, decimal quantity)
    { ArgumentNullException.ThrowIfNull(line); ArgumentNullException.ThrowIfNull(issue); if (issue.SalesInvoiceLineId != line.OriginalSalesInvoiceLineId) throw new ArgumentException("Batch issue must belong to the original invoice line.", nameof(issue)); if (quantity <= 0 || quantity > issue.QuantityIssued) throw new ArgumentOutOfRangeException(nameof(quantity)); return new() { SalesReturnLineId = line.Id, SalesInvoiceBatchIssueId = issue.Id, OriginalSalesInvoiceLineId = line.OriginalSalesInvoiceLineId, ReturnedQuantity = quantity, UnitCostSnapshot = issue.UnitCostSnapshot, CostAmount = quantity * issue.UnitCostSnapshot }; }
}
