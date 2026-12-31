using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Branch.Domain.Procurement.BranchPurchaseOrders;

/// <summary>حالة الأمر كما وصلت من المركز؛ الأرقام هي أرقام المركز، ولا تصل المسودة إلى الفرع.</summary>
public enum BranchPurchaseOrderStatus : byte { Approved = 2, PartiallyReceived = 3, FullyReceived = 4, Cancelled = 5 }

/// <summary>
/// رأس أمر الشراء كما اعتمده المركز.
/// </summary>
public sealed record BranchPurchaseOrderDetails(
    string PurchaseOrderNumber, Guid SupplierId, string SupplierName, DateOnly OrderDate, DateOnly? ExpectedDeliveryDate,
    BranchPurchaseOrderStatus Status, int RevisionNumber, string CurrencyCode);

/// <summary>
/// بند معتمد يصل مع أمر الشراء.
/// </summary>
public sealed record BranchPurchaseOrderItem(
    Guid PurchaseOrderLineId, Guid ProductId, Guid ProductUnitId, string? SupplierProductCode, decimal OrderedQuantity, decimal UnitPurchasePrice);

/// <summary>
/// بند أمر الشراء في نسخة الفرع؛ يُستلم مقابله، ويصبح سعره تكلفة الدفعة.
/// </summary>
public sealed class BranchPurchaseOrderLine : EntityBase
{
    private BranchPurchaseOrderLine() { }
    public Guid BranchPurchaseOrderId { get; private set; }
    /// <summary>The identity of the line in Central.</summary>
    public Guid PurchaseOrderLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public string? SupplierProductCode { get; private set; }
    public decimal OrderedQuantity { get; private set; }
    public decimal UnitPurchasePrice { get; private set; }

    internal static BranchPurchaseOrderLine Create(Guid orderId, BranchPurchaseOrderItem item)
    {
        if (item.PurchaseOrderLineId == Guid.Empty || item.ProductId == Guid.Empty || item.ProductUnitId == Guid.Empty)
            throw new ArgumentException("The line, product and unit identities are required.", nameof(item));
        if (item.OrderedQuantity <= 0 || item.UnitPurchasePrice < 0)
            throw new ArgumentOutOfRangeException(nameof(item), "The quantity must be positive and the price cannot be negative.");
        return new() { BranchPurchaseOrderId = orderId, PurchaseOrderLineId = item.PurchaseOrderLineId, ProductId = item.ProductId,
            ProductUnitId = item.ProductUnitId, SupplierProductCode = item.SupplierProductCode,
            OrderedQuantity = item.OrderedQuantity, UnitPurchasePrice = item.UnitPurchasePrice };
    }
}

/// <summary>
/// جذر نسخة الفرع من أمر شراء معتمد؛ لا يعدّله الفرع، ويتغير فقط بما يصل من المركز (TD-60 وTD-61).
/// </summary>
public sealed class BranchPurchaseOrder : AggregateRoot
{
    private readonly List<BranchPurchaseOrderLine> _lines = [];
    private BranchPurchaseOrder() { }

    /// <summary>The identity of the order in Central; receipts refer to it.</summary>
    public Guid PurchaseOrderId { get; private set; }
    public string PurchaseOrderNumber { get; private set; } = string.Empty;
    public Guid SupplierId { get; private set; }
    public string SupplierName { get; private set; } = string.Empty;
    public DateOnly OrderDate { get; private set; }
    public DateOnly? ExpectedDeliveryDate { get; private set; }
    public BranchPurchaseOrderStatus Status { get; private set; }
    public int RevisionNumber { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public IReadOnlyCollection<BranchPurchaseOrderLine> Lines => _lines.AsReadOnly();

    public static BranchPurchaseOrder CreateFromCentral(
        Guid purchaseOrderId, BranchPurchaseOrderDetails details, IReadOnlyCollection<BranchPurchaseOrderItem> items)
    {
        if (purchaseOrderId == Guid.Empty) throw new ArgumentException("Order identity cannot be empty.", nameof(purchaseOrderId));
        var order = new BranchPurchaseOrder { PurchaseOrderId = purchaseOrderId };
        order.Update(details, items);
        return order;
    }

    /// <summary>
    /// Allows a receipt against the current revision. It also changes the row, because two parallel receipts would each
    /// count the same outstanding quantity.
    /// </summary>
    /// <param name="receivedRevisions">The revisions that earlier receipts of this order belong to.</param>
    /// <param name="atUtc">The time of the receipt.</param>
    public void RegisterReceipt(IEnumerable<int> receivedRevisions, DateTime atUtc)
    {
        ArgumentNullException.ThrowIfNull(receivedRevisions);
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        if (Status == BranchPurchaseOrderStatus.Cancelled)
            throw new RuleViolationException("PurchaseReceipt.OrderCancelled", "The purchase order is cancelled.");
        if (receivedRevisions.Any(x => x != RevisionNumber))
            throw new RuleViolationException("PurchaseReceipt.OrderChanged", "The order was amended after goods were received for an earlier revision.");
        UpdatedAtUtc = atUtc;
    }

    /// <summary>Takes over the current state in Central. The lines change only with a new revision. Invalid content changes nothing.</summary>
    public void Update(BranchPurchaseOrderDetails details, IReadOnlyCollection<BranchPurchaseOrderItem> items)
    {
        ArgumentNullException.ThrowIfNull(details); ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrWhiteSpace(details.PurchaseOrderNumber); ArgumentException.ThrowIfNullOrWhiteSpace(details.SupplierName);
        ArgumentException.ThrowIfNullOrWhiteSpace(details.CurrencyCode); ArgumentOutOfRangeException.ThrowIfLessThan(details.RevisionNumber, 1);
        if (details.SupplierId == Guid.Empty) throw new ArgumentException("Supplier identity cannot be empty.", nameof(details));
        if (!Enum.IsDefined(details.Status)) throw new ArgumentOutOfRangeException(nameof(details), "The order status is unknown.");
        if (items.Count == 0) throw new ArgumentException("An approved order has at least one line.", nameof(items));

        // Every line is checked before the first change, so a refused order stays as it was.
        var lines = items.Select(x => BranchPurchaseOrderLine.Create(Id, x)).ToArray();

        if (details.RevisionNumber != RevisionNumber)
        {
            _lines.Clear();
            _lines.AddRange(lines);
        }
        PurchaseOrderNumber = details.PurchaseOrderNumber; SupplierId = details.SupplierId; SupplierName = details.SupplierName;
        OrderDate = details.OrderDate; ExpectedDeliveryDate = details.ExpectedDeliveryDate; Status = details.Status;
        RevisionNumber = details.RevisionNumber; CurrencyCode = details.CurrencyCode;
    }
}
