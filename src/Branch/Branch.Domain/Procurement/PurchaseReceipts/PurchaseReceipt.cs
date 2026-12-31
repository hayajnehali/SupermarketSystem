using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
namespace Branch.Domain.Procurement.PurchaseReceipts;

/// <summary>
/// حالة الاستلام؛ يبقى Submitted ما دامت فيه كمية زائدة تنتظر قرار المركز، ويصبح Approved فوراً إذا لم توجد زيادة.
/// </summary>
public enum PurchaseReceiptStatus : byte { Draft = 1, Submitted = 2, PartiallyApproved = 3, Approved = 4, Rejected = 5 }

/// <summary>
/// بيانات بند يُستلم مقابل بند أمر الشراء؛ الكميات والتكلفة بوحدة الأمر، ومعامل التحويل يعطي كمية الوحدة الأساسية.
/// </summary>
/// <param name="OutstandingQuantity">What the order line still expects, before this line; more than this is excess.</param>
public sealed record PurchaseReceiptItem(
    Guid PurchaseOrderLineId, Guid ProductId, Guid ProductUnitId, decimal OrderedQuantity, decimal OutstandingQuantity,
    decimal ReceivedQuantity, decimal UnitCost, decimal BaseUnitFactor, Guid WarehouseLocationId, DateOnly? ExpiryDate, string? BatchCode);

/// <summary>
/// بند استلام فعلي يمثل دفعة مورد مستقلة ويحفظ كميتها وتكلفتها وتاريخ صلاحيتها ومكانها.
/// </summary>
public sealed class PurchaseReceiptLine : EntityBase
{
    private PurchaseReceiptLine() { }
    public Guid PurchaseReceiptId { get; private set; }
    public Guid? PurchaseOrderLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal? OrderedQuantitySnapshot { get; private set; }
    public decimal ReceivedQuantity { get; private set; }
    /// <summary>What may be sold: everything within the order, and the excess that Central approved.</summary>
    public decimal AcceptedQuantity { get; private set; }
    public decimal ExcessQuantity { get; private set; }
    public decimal UnitCost { get; private set; }
    /// <summary>How many inventory base units one received unit holds, as it was at the receipt (BRS-PRD-019).</summary>
    public decimal BaseUnitFactor { get; private set; }
    /// <summary>Where the goods were put; the excess stays there until it is decided and returned.</summary>
    public Guid WarehouseLocationId { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public string? BatchCode { get; private set; }

    /// <summary>The part that belongs to the order.</summary>
    public decimal WithinOrderQuantity => ReceivedQuantity - ExcessQuantity;
    public decimal ToBaseUnits(decimal quantity) => quantity * BaseUnitFactor;

    internal static PurchaseReceiptLine Create(Guid purchaseReceiptId, PurchaseReceiptItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.PurchaseOrderLineId == Guid.Empty || item.ProductId == Guid.Empty || item.ProductUnitId == Guid.Empty || item.WarehouseLocationId == Guid.Empty)
            throw new ArgumentException("The order line, product, unit and location identities are required.", nameof(item));
        if (item.OrderedQuantity <= 0 || item.OutstandingQuantity < 0 || item.ReceivedQuantity <= 0 || item.UnitCost < 0 || item.BaseUnitFactor <= 0)
            throw new ArgumentOutOfRangeException(nameof(item), "Quantities, cost and conversion factor must be valid.");
        if (item.BatchCode is { Length: > 80 }) throw new ArgumentOutOfRangeException(nameof(item), "Batch code cannot exceed 80 characters.");
        var excess = Math.Max(0m, item.ReceivedQuantity - item.OutstandingQuantity);
        return new PurchaseReceiptLine { PurchaseReceiptId = purchaseReceiptId, PurchaseOrderLineId = item.PurchaseOrderLineId,
            ProductId = item.ProductId, ProductUnitId = item.ProductUnitId, OrderedQuantitySnapshot = item.OrderedQuantity,
            ReceivedQuantity = item.ReceivedQuantity, ExcessQuantity = excess, AcceptedQuantity = item.ReceivedQuantity - excess,
            UnitCost = item.UnitCost, BaseUnitFactor = item.BaseUnitFactor, WarehouseLocationId = item.WarehouseLocationId,
            ExpiryDate = item.ExpiryDate, BatchCode = item.BatchCode };
    }

    internal void AcceptExcess(decimal approvedExcess) => AcceptedQuantity = WithinOrderQuantity + approvedExcess;
}

/// <summary>
/// جذر استلام المشتريات في الفرع؛ يسجل ما وصل فعلاً مقابل أمر الشراء، ويفصل الزيادة حتى يقرر المركز (BRS-PUR-012 إلى 019).
/// </summary>
/// <remarks>Receiving without an order (BRS-PUR-011) keeps its fields but has no use case yet (TD-63).</remarks>
public sealed class PurchaseReceipt : AggregateRoot
{
    private readonly List<PurchaseReceiptLine> _lines = [];
    private PurchaseReceipt() { }
    public Guid? PurchaseOrderId { get; private set; }
    /// <summary>The approved revision that was received against; an amended order has other lines.</summary>
    public int? PurchaseOrderRevisionNumber { get; private set; }
    public Guid SupplierId { get; private set; }
    public Guid SourceBranchId { get; private set; }
    /// <summary>The number on the paper that came with the goods.</summary>
    public string? DeliveryNoteNumber { get; private set; }
    public bool IsExceptionalReceipt { get; private set; }
    public Guid? ExceptionalApprovalId { get; private set; }
    public string? ExceptionalReason { get; private set; }
    public Guid CreatedByEmployeeId { get; private set; }
    public DateTime? ReceivedAtUtc { get; private set; }
    public Guid? ReceivedByEmployeeId { get; private set; }
    public PurchaseReceiptStatus Status { get; private set; } = PurchaseReceiptStatus.Draft;
    public DateTime? SubmittedAtUtc { get; private set; }
    public DateTime? ExcessDecidedAtUtc { get; private set; }
    public DateTime? ExcessReturnedAtUtc { get; private set; }
    public Guid? ExcessReturnedByEmployeeId { get; private set; }
    public IReadOnlyCollection<PurchaseReceiptLine> Lines => _lines.AsReadOnly();

    /// <summary>Records goods that arrived for an order. Without excess the receipt needs no decision of Central.</summary>
    public static PurchaseReceipt Receive(Guid purchaseOrderId, int revisionNumber, Guid supplierId, Guid branchId, string? deliveryNoteNumber,
        Guid employeeId, DateTime receivedAtUtc, IReadOnlyCollection<PurchaseReceiptItem> items)
    {
        if (purchaseOrderId == Guid.Empty || supplierId == Guid.Empty || branchId == Guid.Empty || employeeId == Guid.Empty)
            throw new ArgumentException("Order, supplier, branch and employee identities are required.");
        ArgumentOutOfRangeException.ThrowIfLessThan(revisionNumber, 1);
        if (deliveryNoteNumber is { Length: > 80 }) throw new ArgumentOutOfRangeException(nameof(deliveryNoteNumber));
        EnsureUtc(receivedAtUtc, nameof(receivedAtUtc)); ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0) throw new ArgumentException("A purchase receipt requires at least one line.", nameof(items));

        var receipt = new PurchaseReceipt { PurchaseOrderId = purchaseOrderId, PurchaseOrderRevisionNumber = revisionNumber, SupplierId = supplierId,
            SourceBranchId = branchId, DeliveryNoteNumber = deliveryNoteNumber, CreatedByEmployeeId = employeeId, CreatedAtUtc = receivedAtUtc,
            ReceivedAtUtc = receivedAtUtc, ReceivedByEmployeeId = employeeId, SubmittedAtUtc = receivedAtUtc };
        receipt._lines.AddRange(items.Select(x => PurchaseReceiptLine.Create(receipt.Id, x)));
        receipt.Status = receipt._lines.Any(x => x.ExcessQuantity > 0) ? PurchaseReceiptStatus.Submitted : PurchaseReceiptStatus.Approved;
        return receipt;
    }

    /// <summary>
    /// Applies the decision of Central on every line with excess, and returns the lines whose excess was approved now.
    /// The same decision again changes nothing and returns no line.
    /// </summary>
    public IReadOnlyList<(PurchaseReceiptLine Line, decimal ApprovedExcess)> ApplyExcessDecision(
        IReadOnlyDictionary<Guid, decimal> approvedExcess, DateTime decidedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(approvedExcess); EnsureUtc(decidedAtUtc, nameof(decidedAtUtc));
        var excessLines = _lines.Where(x => x.ExcessQuantity > 0).ToArray();
        if (excessLines.Length != approvedExcess.Count || excessLines.Any(x => !approvedExcess.TryGetValue(x.Id, out var approved)
            || approved < 0 || approved > x.ExcessQuantity))
            throw new ArgumentException("The decision must cover every line with excess, and cannot approve more than the excess.", nameof(approvedExcess));
        if (ExcessDecidedAtUtc is not null)
            return excessLines.All(x => x.AcceptedQuantity == x.WithinOrderQuantity + approvedExcess[x.Id]) ? []
                : throw new ArgumentException("Central already sent another decision for this receipt.", nameof(approvedExcess));

        foreach (var line in excessLines) line.AcceptExcess(approvedExcess[line.Id]);
        ExcessDecidedAtUtc = decidedAtUtc;
        Status = _lines.All(x => x.AcceptedQuantity == x.ReceivedQuantity) ? PurchaseReceiptStatus.Approved :
            _lines.All(x => x.AcceptedQuantity == 0) ? PurchaseReceiptStatus.Rejected : PurchaseReceiptStatus.PartiallyApproved;
        return [.. excessLines.Where(x => approvedExcess[x.Id] > 0).Select(x => (x, approvedExcess[x.Id]))];
    }

    /// <summary>Records that the refused excess went back to the supplier, and returns the lines that hold it.</summary>
    public IReadOnlyList<PurchaseReceiptLine> ReturnRefusedExcess(Guid employeeId, DateTime atUtc)
    {
        if (employeeId == Guid.Empty) throw new ArgumentException("Employee identity cannot be empty.", nameof(employeeId));
        EnsureUtc(atUtc, nameof(atUtc));
        if (_lines.All(x => x.ExcessQuantity == 0)) throw NoRefusedExcess();
        if (ExcessDecidedAtUtc is null) throw new RuleViolationException("PurchaseReceipt.ExcessNotDecided", "Central has not decided on the excess of this receipt.");
        if (ExcessReturnedAtUtc is not null) throw new RuleViolationException("PurchaseReceipt.ExcessAlreadyReturned", "The refused excess is already returned.");
        var refused = _lines.Where(x => x.AcceptedQuantity < x.ReceivedQuantity).ToArray();
        if (refused.Length == 0) throw NoRefusedExcess();
        ExcessReturnedAtUtc = atUtc; ExcessReturnedByEmployeeId = employeeId;
        return refused;
    }

    private static RuleViolationException NoRefusedExcess() => new("PurchaseReceipt.NoRefusedExcess", "This receipt has no refused excess.");
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
