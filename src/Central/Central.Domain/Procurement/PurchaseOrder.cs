using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Procurement;

public enum PurchaseOrderStatus : byte { Draft = 1, Approved = 2, PartiallyReceived = 3, FullyReceived = 4, Cancelled = 5 }

/// <summary>
/// بند أمر شراء يحفظ لقطة المنتج والوحدة والكمية والسعر ويتبع جذر أمر الشراء.
/// </summary>
public sealed class PurchaseOrderLine : EntityBase
{
    private PurchaseOrderLine() { }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public string? SupplierProductCodeSnapshot { get; private set; }
    public decimal OrderedQuantity { get; private set; }
    public decimal UnitPurchasePrice { get; private set; }
    public decimal LineTotal { get; private set; }
    internal static PurchaseOrderLine Create(Guid productId, Guid unitId, decimal quantity, decimal price, string? supplierCode)
    {
        if (productId == Guid.Empty || unitId == Guid.Empty) throw new ArgumentException("Product and unit identities are required.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (price < 0) throw new ArgumentOutOfRangeException(nameof(price));
        if (supplierCode?.Length > 80) throw new ArgumentOutOfRangeException(nameof(supplierCode));
        return new PurchaseOrderLine { ProductId = productId, ProductUnitId = unitId, OrderedQuantity = quantity, UnitPurchasePrice = price,
            LineTotal = decimal.Round(quantity * price, 3, MidpointRounding.AwayFromZero), SupplierProductCodeSnapshot = supplierCode };
    }
}

/// <summary>
/// لقطة بند مثبتة ضمن نسخة أمر شراء معتمدة، وتحفظ السعر والكمية دون تعديل النسخ السابقة.
/// </summary>
public sealed class PurchaseOrderRevisionLine : EntityBase
{
    private PurchaseOrderRevisionLine() { }
    public Guid PurchaseOrderLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal OrderedQuantity { get; private set; }
    public decimal UnitPurchasePrice { get; private set; }
    public decimal LineTotal { get; private set; }
    internal static PurchaseOrderRevisionLine From(PurchaseOrderLine line) => new()
    { PurchaseOrderLineId = line.Id, ProductId = line.ProductId, ProductUnitId = line.ProductUnitId, OrderedQuantity = line.OrderedQuantity, UnitPurchasePrice = line.UnitPurchasePrice, LineTotal = line.LineTotal };
}

/// <summary>
/// نسخة معتمدة غير قابلة للتعديل لأمر الشراء وبنوده.
/// </summary>
public sealed class PurchaseOrderRevision : EntityBase
{
    private readonly List<PurchaseOrderRevisionLine> _lines = [];
    private PurchaseOrderRevision() { }
    public int RevisionNumber { get; private set; }
    public Guid ApprovedByUserId { get; private set; }
    public DateTime ApprovedAtUtc { get; private set; }
    public decimal Subtotal { get; private set; }
    public IReadOnlyCollection<PurchaseOrderRevisionLine> Lines => _lines.AsReadOnly();
    internal static PurchaseOrderRevision Create(int number, Guid approver, DateTime atUtc, IEnumerable<PurchaseOrderLine> lines)
    {
        if (number <= 0) throw new ArgumentOutOfRangeException(nameof(number)); if (approver == Guid.Empty) throw new ArgumentException("Approver identity is required.", nameof(approver));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        var snapshot = lines.Select(PurchaseOrderRevisionLine.From).ToArray(); if (snapshot.Length == 0) throw new InvalidOperationException("An approved revision must contain lines.");
        var result = new PurchaseOrderRevision { RevisionNumber = number, ApprovedByUserId = approver, ApprovedAtUtc = atUtc, Subtotal = snapshot.Sum(x => x.LineTotal) }; result._lines.AddRange(snapshot); return result;
    }
}

/// <summary>
/// جذر أمر الشراء المركزي؛ يثبت البنود والأسعار عند الاعتماد ويمنع اعتماد طلب لمورد غير معتمد.
/// </summary>
public sealed class PurchaseOrder : AggregateRoot
{
    private readonly List<PurchaseOrderLine> _lines = [];
    private readonly List<PurchaseOrderRevision> _revisions = [];
    private PurchaseOrder() { }
    public string PurchaseOrderNumber { get; private set; } = string.Empty;
    public Guid SupplierId { get; private set; }
    public Guid? PurchaseRequestId { get; private set; }
    public DateOnly OrderDate { get; private set; }
    public DateOnly? ExpectedDeliveryDate { get; private set; }
    public PurchaseOrderStatus Status { get; private set; } = PurchaseOrderStatus.Draft;
    public int? CurrentRevisionNumber { get; private set; }
    public string CurrencyCode { get; private set; } = "JOD";
    public decimal Subtotal { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public IReadOnlyCollection<PurchaseOrderLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<PurchaseOrderRevision> Revisions => _revisions.AsReadOnly();

    public static PurchaseOrder Create(string number, Guid supplierId, Guid? requestId, DateOnly orderDate, DateOnly? expectedDate,
        string currencyCode, Guid creatorId, DateTime createdAtUtc)
    {
        Required(number, 40, nameof(number)); Identity(supplierId, nameof(supplierId));
        if (requestId == Guid.Empty) throw new ArgumentException("Request identity cannot be empty when supplied.", nameof(requestId));
        if (expectedDate.HasValue && expectedDate.Value < orderDate) throw new ArgumentOutOfRangeException(nameof(expectedDate));
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);
        if (currencyCode.Length != 3 || currencyCode.Any(c => !char.IsAsciiLetter(c))) throw new ArgumentException("Currency code must contain three ASCII letters.", nameof(currencyCode));
        Identity(creatorId, nameof(creatorId)); Utc(createdAtUtc, nameof(createdAtUtc));
        return new PurchaseOrder { PurchaseOrderNumber = number, SupplierId = supplierId, PurchaseRequestId = requestId, OrderDate = orderDate,
            ExpectedDeliveryDate = expectedDate, CurrencyCode = currencyCode.ToUpperInvariant(), CreatedByUserId = creatorId, CreatedAtUtc = createdAtUtc };
    }
    public void AddLine(Guid productId, Guid unitId, decimal quantity, decimal price, string? supplierCode = null)
    {
        EnsureDraft(); var line = PurchaseOrderLine.Create(productId, unitId, quantity, price, supplierCode); _lines.Add(line); Subtotal += line.LineTotal;
    }
    public void Approve(Guid actorId, DateTime atUtc, bool supplierIsApproved)
    {
        EnsureDraft(); if (!supplierIsApproved) throw new InvalidOperationException("Supplier must be approved before purchase-order approval.");
        if (_lines.Count == 0) throw new InvalidOperationException("A purchase order requires at least one line.");
        Identity(actorId, nameof(actorId)); Utc(atUtc, nameof(atUtc)); ApprovedByUserId = actorId; ApprovedAtUtc = atUtc;
        CurrentRevisionNumber = 1; _revisions.Add(PurchaseOrderRevision.Create(1, actorId, atUtc, _lines)); Status = PurchaseOrderStatus.Approved;
    }
    public void AmendApprovedOrder(Guid actorId, DateTime atUtc, IEnumerable<(Guid ProductId, Guid ProductUnitId, decimal Quantity, decimal UnitPrice, string? SupplierCode)> lines)
    {
        if (Status is not (PurchaseOrderStatus.Approved or PurchaseOrderStatus.PartiallyReceived)) throw new InvalidOperationException("Only an approved order can be amended.");
        Identity(actorId, nameof(actorId)); Utc(atUtc, nameof(atUtc)); if (atUtc < ApprovedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); ArgumentNullException.ThrowIfNull(lines);
        var replacement = lines.ToArray(); if (replacement.Length == 0) throw new ArgumentException("An amendment must contain at least one line.", nameof(lines));
        var amended = replacement.Select(x => PurchaseOrderLine.Create(x.ProductId, x.ProductUnitId, x.Quantity, x.UnitPrice, x.SupplierCode)).ToArray();
        var next = checked((CurrentRevisionNumber ?? 0) + 1); var revision = PurchaseOrderRevision.Create(next, actorId, atUtc, amended);
        _lines.Clear(); _lines.AddRange(amended); Subtotal = revision.Subtotal; _revisions.Add(revision); CurrentRevisionNumber = next; ApprovedByUserId = actorId; ApprovedAtUtc = atUtc;
    }
    public void Cancel()
    {
        if (Status is not (PurchaseOrderStatus.Draft or PurchaseOrderStatus.Approved)) throw new InvalidOperationException("Order cannot be cancelled after receiving starts or completes.");
        Status = PurchaseOrderStatus.Cancelled;
    }
    public void SetReceivingStatus(PurchaseOrderStatus next)
    {
        if (Status is not (PurchaseOrderStatus.Approved or PurchaseOrderStatus.PartiallyReceived) ||
            next is not (PurchaseOrderStatus.PartiallyReceived or PurchaseOrderStatus.FullyReceived))
            throw new InvalidOperationException("Invalid receiving transition.");
        Status = next;
    }
    private void EnsureDraft() { if (Status != PurchaseOrderStatus.Draft) throw new InvalidOperationException("Approved order snapshots are immutable."); }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
