using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
namespace Central.Domain.Procurement.PurchaseOrders;

public enum PurchaseOrderStatus : byte { Draft = 1, Approved = 2, PartiallyReceived = 3, FullyReceived = 4, Cancelled = 5 }

/// <summary>
/// بيانات بند يُطلب من المورد قبل أن يصبح جزءاً من أمر الشراء، ومعها عدد المنازل العشرية التي تقبلها الوحدة.
/// </summary>
public sealed record PurchaseOrderItem(
    Guid ProductId, Guid ProductUnitId, decimal Quantity, decimal UnitPurchasePrice, string? SupplierProductCode, byte QuantityPrecision);

/// <summary>
/// بند أمر شراء يحفظ لقطة المنتج والوحدة والكمية والسعر ويتبع جذر أمر الشراء.
/// </summary>
public sealed class PurchaseOrderLine : EntityBase
{
    /// <summary>The highest quantity that can be stored.</summary>
    public const decimal MaxQuantity = ProcurementInput.MaxAmount;

    private PurchaseOrderLine() { }
    public Guid PurchaseOrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public string? SupplierProductCodeSnapshot { get; private set; }
    public decimal OrderedQuantity { get; private set; }
    public decimal UnitPurchasePrice { get; private set; }
    public decimal LineTotal { get; private set; }
    internal static PurchaseOrderLine Create(Guid orderId, PurchaseOrderItem item)
    {
        ProcurementInput.EnsureIdentity(item.ProductId, nameof(item.ProductId)); ProcurementInput.EnsureIdentity(item.ProductUnitId, nameof(item.ProductUnitId));
        if (item.Quantity <= 0) throw new InvalidInputException(ValidationMessageKeys.GreaterThan, "The quantity must be positive.", nameof(item.Quantity), 0);
        if (decimal.Round(item.Quantity, item.QuantityPrecision) != item.Quantity) throw new InvalidInputException(ValidationMessageKeys.TooManyDecimals, "The quantity has more decimals than its unit allows.", nameof(item.Quantity), (int)item.QuantityPrecision);
        ProcurementInput.EnsureValidAmount(item.Quantity, nameof(item.Quantity)); ProcurementInput.EnsureValidAmount(item.UnitPurchasePrice, nameof(item.UnitPurchasePrice));
        ProcurementInput.EnsureMaxLength(item.SupplierProductCode, 80, nameof(item.SupplierProductCode));
        return new PurchaseOrderLine { PurchaseOrderId = orderId, ProductId = item.ProductId, ProductUnitId = item.ProductUnitId, OrderedQuantity = item.Quantity,
            UnitPurchasePrice = item.UnitPurchasePrice, LineTotal = CalculateLineTotal(item), SupplierProductCodeSnapshot = item.SupplierProductCode };
    }
    // Two storable factors can have a product that cannot be stored, or that even decimal cannot hold.
    private static decimal CalculateLineTotal(PurchaseOrderItem item)
    {
        if (item.UnitPurchasePrice > 0 && item.Quantity > ProcurementInput.MaxAmount / item.UnitPurchasePrice)
            throw new InvalidInputException("PurchaseOrder.TotalTooLarge", "The order total is too large.", nameof(item.Quantity));
        return decimal.Round(item.Quantity * item.UnitPurchasePrice, 3, MidpointRounding.AwayFromZero);
    }
}

/// <summary>
/// لقطة بند مثبتة ضمن نسخة أمر شراء معتمدة، وتحفظ السعر والكمية دون تعديل النسخ السابقة.
/// </summary>
public sealed class PurchaseOrderRevisionLine : EntityBase
{
    private PurchaseOrderRevisionLine() { }
    public Guid PurchaseOrderRevisionId { get; private set; }
    public Guid PurchaseOrderLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public string? SupplierProductCodeSnapshot { get; private set; }
    public decimal OrderedQuantity { get; private set; }
    public decimal UnitPurchasePrice { get; private set; }
    public decimal LineTotal { get; private set; }
    internal static PurchaseOrderRevisionLine CreateFromOrderLine(Guid revisionId, PurchaseOrderLine line) => new()
    {
        PurchaseOrderRevisionId = revisionId, PurchaseOrderLineId = line.Id, ProductId = line.ProductId, ProductUnitId = line.ProductUnitId,
        SupplierProductCodeSnapshot = line.SupplierProductCodeSnapshot, OrderedQuantity = line.OrderedQuantity,
        UnitPurchasePrice = line.UnitPurchasePrice, LineTotal = line.LineTotal
    };
}

/// <summary>
/// نسخة معتمدة غير قابلة للتعديل لأمر الشراء وبنوده.
/// </summary>
public sealed class PurchaseOrderRevision : EntityBase
{
    private readonly List<PurchaseOrderRevisionLine> _lines = [];
    private PurchaseOrderRevision() { }
    public Guid PurchaseOrderId { get; private set; }
    public int RevisionNumber { get; private set; }
    public Guid ApprovedByUserId { get; private set; }
    public DateTime ApprovedAtUtc { get; private set; }
    public decimal Subtotal { get; private set; }
    public IReadOnlyCollection<PurchaseOrderRevisionLine> Lines => _lines.AsReadOnly();
    internal static PurchaseOrderRevision Create(Guid orderId, int number, Guid approver, DateTime atUtc, decimal subtotal, IEnumerable<PurchaseOrderLine> lines)
    {
        var revision = new PurchaseOrderRevision { PurchaseOrderId = orderId, RevisionNumber = number, ApprovedByUserId = approver, ApprovedAtUtc = atUtc, Subtotal = subtotal };
        revision._lines.AddRange(lines.Select(x => PurchaseOrderRevisionLine.CreateFromOrderLine(revision.Id, x)));
        return revision;
    }
}

/// <summary>
/// جذر أمر الشراء المركزي؛ يصدر لمورد معتمد وفرع مستلم واحد، ويثبت البنود والأسعار في نسخة محفوظة عند كل اعتماد (TD-60).
/// </summary>
public sealed class PurchaseOrder : AggregateRoot
{
    private readonly List<PurchaseOrderLine> _lines = [];
    private readonly List<PurchaseOrderRevision> _revisions = [];
    private PurchaseOrder() { }
    public string PurchaseOrderNumber { get; private set; } = string.Empty;
    public Guid SupplierId { get; private set; }
    /// <summary>The one branch that receives the goods.</summary>
    public Guid BranchId { get; private set; }
    public Guid? PurchaseRequestId { get; private set; }
    public DateOnly OrderDate { get; private set; }
    public DateOnly? ExpectedDeliveryDate { get; private set; }
    /// <summary>The terms agreed with the supplier for this order, in free text.</summary>
    public string? Terms { get; private set; }
    public PurchaseOrderStatus Status { get; private set; } = PurchaseOrderStatus.Draft;
    public int? CurrentRevisionNumber { get; private set; }
    public string CurrencyCode { get; private set; } = "JOD";
    public decimal Subtotal { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? CancelledByUserId { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }
    public string? CancellationReason { get; private set; }
    public IReadOnlyCollection<PurchaseOrderLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<PurchaseOrderRevision> Revisions => _revisions.AsReadOnly();

    public static PurchaseOrder Create(string number, Guid supplierId, bool supplierIsApproved, Guid branchId, DateOnly orderDate,
        DateOnly? expectedDeliveryDate, string? terms, IReadOnlyCollection<PurchaseOrderItem> items)
    {
        ProcurementInput.EnsureRequiredText(number, 40, nameof(number));
        ProcurementInput.EnsureIdentity(supplierId, nameof(supplierId)); ProcurementInput.EnsureIdentity(branchId, nameof(branchId));
        EnsureApprovedSupplier(supplierIsApproved);
        var order = new PurchaseOrder { PurchaseOrderNumber = number, SupplierId = supplierId, BranchId = branchId, OrderDate = orderDate };
        order.SetDetails(expectedDeliveryDate, terms);
        order.ReplaceLines(items);
        return order;
    }

    /// <summary>Replaces the details and every line of a draft; the supplier and the branch stay.</summary>
    public void UpdateDraft(DateOnly? expectedDeliveryDate, string? terms, IReadOnlyCollection<PurchaseOrderItem> items, DateTime changedAtUtc)
    {
        EnsureDraft();
        SetDetails(expectedDeliveryDate, terms);
        ReplaceLines(items);
        MarkUpdated(changedAtUtc);
    }

    public void Approve(Guid actorId, DateTime atUtc, bool supplierIsApproved)
    {
        EnsureDraft(); EnsureApprovedSupplier(supplierIsApproved);
        Status = PurchaseOrderStatus.Approved;
        AddRevision(actorId, atUtc);
    }

    /// <summary>
    /// Replaces the lines of an approved order in a new revision. Once receiving starts, received goods refer to
    /// the lines, so they no longer change.
    /// </summary>
    public void Amend(Guid actorId, DateTime atUtc, bool supplierIsApproved, IReadOnlyCollection<PurchaseOrderItem> items)
    {
        if (Status != PurchaseOrderStatus.Approved)
            throw new RuleViolationException("PurchaseOrder.NotAmendable", "Only an approved order that is not received yet can be amended.");
        EnsureApprovedSupplier(supplierIsApproved);
        ReplaceLines(items);
        AddRevision(actorId, atUtc);
    }

    public void Cancel(Guid actorId, DateTime atUtc, string reason)
    {
        if (Status is not (PurchaseOrderStatus.Draft or PurchaseOrderStatus.Approved))
            throw new RuleViolationException("PurchaseOrder.NotCancellable", "Only a draft or an approved order that is not received yet can be cancelled.");
        ProcurementInput.EnsureIdentity(actorId, nameof(actorId)); ProcurementInput.EnsureUtc(atUtc, nameof(atUtc)); ProcurementInput.EnsureRequiredText(reason, 500, nameof(reason));
        Status = PurchaseOrderStatus.Cancelled; CancelledByUserId = actorId; CancelledAtUtc = atUtc; CancellationReason = reason;
    }

    /// <summary>
    /// Follows what the branch received. Returns false, and changes nothing, when the order was cancelled or amended before
    /// the receipt arrived.
    /// </summary>
    /// <param name="revisionNumber">The revision that the branch received against.</param>
    /// <param name="receivedByLine">Everything received for each order line so far, without excess.</param>
    public bool UpdateReceivingStatus(int revisionNumber, IReadOnlyDictionary<Guid, decimal> receivedByLine)
    {
        ArgumentNullException.ThrowIfNull(receivedByLine);
        if (Status is PurchaseOrderStatus.Draft or PurchaseOrderStatus.Cancelled || revisionNumber != CurrentRevisionNumber)
            return false;
        Status = _lines.All(x => receivedByLine.GetValueOrDefault(x.Id) >= x.OrderedQuantity)
            ? PurchaseOrderStatus.FullyReceived : PurchaseOrderStatus.PartiallyReceived;
        return true;
    }

    private void SetDetails(DateOnly? expectedDeliveryDate, string? terms)
    {
        if (expectedDeliveryDate < OrderDate)
            throw new InvalidInputException("PurchaseOrder.DeliveryBeforeOrder", "The expected delivery cannot precede the order date.", nameof(expectedDeliveryDate));
        ProcurementInput.EnsureMaxLength(terms, 1000, nameof(terms));
        ExpectedDeliveryDate = expectedDeliveryDate; Terms = terms;
    }

    private void ReplaceLines(IReadOnlyCollection<PurchaseOrderItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0) throw new InvalidInputException("PurchaseOrder.LinesRequired", "A purchase order requires at least one line.", nameof(items));
        var lines = items.Select(x => PurchaseOrderLine.Create(Id, x)).ToArray();
        var subtotal = lines.Sum(x => x.LineTotal);
        if (subtotal > ProcurementInput.MaxAmount) throw new InvalidInputException("PurchaseOrder.TotalTooLarge", "The order total is too large.", nameof(items));
        _lines.Clear(); _lines.AddRange(lines);
        Subtotal = subtotal;
    }

    private void AddRevision(Guid actorId, DateTime atUtc)
    {
        ProcurementInput.EnsureIdentity(actorId, nameof(actorId)); ProcurementInput.EnsureUtc(atUtc, nameof(atUtc));
        CurrentRevisionNumber = (CurrentRevisionNumber ?? 0) + 1; ApprovedByUserId = actorId; ApprovedAtUtc = atUtc;
        _revisions.Add(PurchaseOrderRevision.Create(Id, CurrentRevisionNumber.Value, actorId, atUtc, Subtotal, _lines));
    }

    // Lines have their own version, so changing the order row is what makes an edit conflict with a parallel approval.
    private void MarkUpdated(DateTime atUtc) { ProcurementInput.EnsureUtc(atUtc, nameof(atUtc)); UpdatedAtUtc = atUtc; }
    private void EnsureDraft() { if (Status != PurchaseOrderStatus.Draft) throw new RuleViolationException("PurchaseOrder.NotDraft", "Only a draft order can be changed or approved."); }
    private static void EnsureApprovedSupplier(bool supplierIsApproved)
    { if (!supplierIsApproved) throw new RuleViolationException("PurchaseOrder.SupplierNotApproved", "Purchase orders need an approved supplier."); }
}
