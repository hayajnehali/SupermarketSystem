using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
namespace Central.Domain.Procurement.BranchPurchaseReceipts;

/// <summary>
/// بيانات بند استلام كما وصلت من الفرع.
/// </summary>
public sealed record BranchPurchaseReceiptItem(
    Guid PurchaseReceiptLineId, Guid PurchaseOrderLineId, Guid ProductId, Guid ProductUnitId, decimal ReceivedQuantity,
    decimal ExcessQuantity, decimal UnitCost, DateOnly? ExpiryDate, string? BatchCode);

/// <summary>
/// بند استلام في نسخة المركز؛ يحمل الكمية الزائدة وما اعتمده المركز منها.
/// </summary>
public sealed class BranchPurchaseReceiptLine : EntityBase
{
    private BranchPurchaseReceiptLine() { }
    public Guid BranchPurchaseReceiptId { get; private set; }
    /// <summary>The identity of the line in the branch.</summary>
    public Guid PurchaseReceiptLineId { get; private set; }
    public Guid PurchaseOrderLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal ReceivedQuantity { get; private set; }
    public decimal ExcessQuantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public string? BatchCode { get; private set; }
    /// <summary>Empty until Central decides, and for a line without excess.</summary>
    public decimal? ApprovedExcessQuantity { get; private set; }

    internal static BranchPurchaseReceiptLine Create(Guid receiptId, BranchPurchaseReceiptItem item)
    {
        if (item.PurchaseReceiptLineId == Guid.Empty) throw new ArgumentException("The line identity is required.", nameof(item));
        if (item.ReceivedQuantity <= 0 || item.ExcessQuantity < 0 || item.ExcessQuantity > item.ReceivedQuantity || item.UnitCost < 0)
            throw new ArgumentException("The quantities or the cost of a line are not valid.", nameof(item));
        if (item.BatchCode is { Length: > 80 }) throw new ArgumentException("The batch code is too long.", nameof(item));
        return new() { BranchPurchaseReceiptId = receiptId, PurchaseReceiptLineId = item.PurchaseReceiptLineId, PurchaseOrderLineId = item.PurchaseOrderLineId,
            ProductId = item.ProductId, ProductUnitId = item.ProductUnitId, ReceivedQuantity = item.ReceivedQuantity, ExcessQuantity = item.ExcessQuantity,
            UnitCost = item.UnitCost, ExpiryDate = item.ExpiryDate, BatchCode = item.BatchCode };
    }

    internal void SetApprovedExcess(decimal approvedExcess) => ApprovedExcessQuantity = approvedExcess;
}

/// <summary>
/// جذر نسخة المركز من استلام فعلي في فرع؛ الاستلام واقعة لا يغيّرها المركز، ويقرر فقط في كميتها الزائدة (TD-63).
/// </summary>
public sealed class BranchPurchaseReceipt : AggregateRoot
{
    private readonly List<BranchPurchaseReceiptLine> _lines = [];
    private BranchPurchaseReceipt() { }

    /// <summary>The identity of the receipt in the branch.</summary>
    public Guid PurchaseReceiptId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid PurchaseOrderId { get; private set; }
    public int PurchaseOrderRevisionNumber { get; private set; }
    public string? DeliveryNoteNumber { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
    public Guid ReceivedByEmployeeId { get; private set; }
    /// <summary>
    /// The order was cancelled or amended before this receipt reached Central. The goods are in the branch all the same,
    /// so the receipt is kept and the order is not changed.
    /// </summary>
    public bool HasOrderConflict { get; private set; }
    public DateTime? ExcessDecidedAtUtc { get; private set; }
    public DateTime? ExcessReturnedAtUtc { get; private set; }
    public IReadOnlyCollection<BranchPurchaseReceiptLine> Lines => _lines.AsReadOnly();

    public static BranchPurchaseReceipt CreateFromBranch(Guid purchaseReceiptId, Guid branchId, Guid purchaseOrderId, int revisionNumber,
        string? deliveryNoteNumber, DateTime receivedAtUtc, Guid employeeId, bool hasOrderConflict, IReadOnlyCollection<BranchPurchaseReceiptItem> items)
    {
        if (purchaseReceiptId == Guid.Empty || branchId == Guid.Empty || purchaseOrderId == Guid.Empty || employeeId == Guid.Empty)
            throw new ArgumentException("Receipt, branch, order and employee identities are required.");
        if (deliveryNoteNumber is { Length: > 80 }) throw new ArgumentException("The delivery note number is too long.", nameof(deliveryNoteNumber));
        EnsureUtc(receivedAtUtc, nameof(receivedAtUtc)); ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0) throw new ArgumentException("A receipt has at least one line.", nameof(items));
        if (items.Select(x => x.PurchaseReceiptLineId).Distinct().Count() != items.Count) throw new ArgumentException("A line appears twice.", nameof(items));
        var receipt = new BranchPurchaseReceipt { PurchaseReceiptId = purchaseReceiptId, BranchId = branchId, PurchaseOrderId = purchaseOrderId,
            PurchaseOrderRevisionNumber = revisionNumber, DeliveryNoteNumber = deliveryNoteNumber, ReceivedAtUtc = receivedAtUtc,
            ReceivedByEmployeeId = employeeId, HasOrderConflict = hasOrderConflict };
        receipt._lines.AddRange(items.Select(x => BranchPurchaseReceiptLine.Create(receipt.Id, x)));
        return receipt;
    }

    /// <summary>The branch confirmed that the refused excess is back with the supplier.</summary>
    public void RecordExcessReturn(DateTime? returnedAtUtc)
    {
        if (returnedAtUtc is not { } at || ExcessReturnedAtUtc is not null) return;
        EnsureUtc(at, nameof(returnedAtUtc));
        ExcessReturnedAtUtc = at;
    }

    /// <summary>Decides once on every line with excess; what is not approved goes back to the supplier.</summary>
    public void DecideExcess(IReadOnlyDictionary<Guid, decimal> approvedExcess, DateTime atUtc)
    {
        ArgumentNullException.ThrowIfNull(approvedExcess); EnsureUtc(atUtc, nameof(atUtc));
        var excessLines = _lines.Where(x => x.ExcessQuantity > 0).ToArray();
        if (excessLines.Length == 0) throw new RuleViolationException("PurchaseReceipt.NoExcess", "This receipt has no excess.");
        if (ExcessDecidedAtUtc is not null) throw new RuleViolationException("PurchaseReceipt.ExcessAlreadyDecided", "The excess of this receipt is already decided.");
        if (excessLines.Length != approvedExcess.Count || excessLines.Any(x => !approvedExcess.ContainsKey(x.PurchaseReceiptLineId)))
            throw new InvalidInputException("PurchaseReceipt.DecisionIncomplete", "The decision must cover every line with excess and no other line.", nameof(approvedExcess));
        if (excessLines.FirstOrDefault(x => approvedExcess[x.PurchaseReceiptLineId] > x.ExcessQuantity) is { } line)
            throw new InvalidInputException(ValidationMessageKeys.AtMost, "The approved quantity is higher than the excess.", nameof(approvedExcess), line.ExcessQuantity);
        if (approvedExcess.Values.Any(x => x < 0))
            throw new InvalidInputException(ValidationMessageKeys.AtLeast, "The approved quantity cannot be negative.", nameof(approvedExcess), 0);
        foreach (var item in excessLines) item.SetApprovedExcess(approvedExcess[item.PurchaseReceiptLineId]);
        ExcessDecidedAtUtc = atUtc;
    }

    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
