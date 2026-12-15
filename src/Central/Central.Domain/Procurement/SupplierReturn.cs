using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Procurement;

public enum SupplierReturnStatus : byte { Requested = 1, UnderReview = 2, Approved = 3, Rejected = 4, Prepared = 5, HandedOver = 6, Settled = 7, Closed = 8 }
public enum SupplierReturnReason : byte { Damaged = 1, Expired = 2, IncorrectItem = 3, ExcessQuantity = 4, QualityIssue = 5, Recall = 6, Other = 7 }
public enum SupplierReturnEventType : byte { Prepared = 1, HandedOver = 2, SupplierResponse = 3, Completed = 4 }
public enum SupplierReturnCompensationMethod : byte { Refund = 1, Replacement = 2, CreditNote = 3, AgreedPerCase = 4 }

/// <summary>
/// بند إرجاع مورد؛ يربط الكمية بالاستلام والدفعة الأصلية ويحفظ سبب الإرجاع وتكلفته التاريخية.
/// </summary>
public sealed class SupplierReturnLine : EntityBase
{
    private SupplierReturnLine() { }
    public Guid PurchaseReceiptLineId { get; private set; }
    public Guid InventoryBatchId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal ReturnQuantity { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public SupplierReturnReason ReturnReason { get; private set; }
    public string? ReturnReasonDetails { get; private set; }
    internal static SupplierReturnLine Create(Guid receiptLineId, Guid batchId, Guid productId, Guid unitId, decimal quantity,
        decimal unitCost, SupplierReturnReason reason, string? details)
    {
        if (receiptLineId == Guid.Empty || batchId == Guid.Empty || productId == Guid.Empty || unitId == Guid.Empty)
            throw new ArgumentException("Receipt, batch, product and unit identities are required.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (unitCost < 0) throw new ArgumentOutOfRangeException(nameof(unitCost));
        if (!Enum.IsDefined(reason)) throw new ArgumentOutOfRangeException(nameof(reason));
        if (reason == SupplierReturnReason.Other)
        {
            if (string.IsNullOrWhiteSpace(details)) throw new ArgumentException("Other return reason requires details.", nameof(details));
            if (details.Length > 500) throw new ArgumentOutOfRangeException(nameof(details));
        }
        else if (details is not null) throw new ArgumentException("Reason details are allowed only for Other.", nameof(details));
        return new SupplierReturnLine { PurchaseReceiptLineId = receiptLineId, InventoryBatchId = batchId,
            ProductId = productId, ProductUnitId = unitId, ReturnQuantity = quantity, UnitCostSnapshot = unitCost,
            ReturnReason = reason, ReturnReasonDetails = details };
    }
}

/// <summary>
/// حدث إرجاع مورد مصدره Branch؛ يحفظ التحضير والتسليم الفعلي ورد المورد كسجل تاريخي append-only.
/// </summary>
public sealed class SupplierReturnEvent : EntityBase
{
    private SupplierReturnEvent() { }
    public SupplierReturnEventType EventType { get; private set; }
    public Guid ActorEmployeeId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public string? Notes { get; private set; }
    public string? DocumentReference { get; private set; }
    internal static SupplierReturnEvent Create(SupplierReturnEventType type, Guid actorId, DateTime atUtc, string? notes, string? documentReference)
    {
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (actorId == Guid.Empty) throw new ArgumentException("Employee identity cannot be empty.", nameof(actorId));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        if (notes?.Length > 1000 || documentReference?.Length > 500) throw new ArgumentOutOfRangeException(nameof(notes));
        return new SupplierReturnEvent { EventType = type, ActorEmployeeId = actorId, OccurredAtUtc = atUtc, Notes = notes, DocumentReference = documentReference };
    }
}

/// <summary>
/// تسوية المورد النهائية؛ تحفظ طريقة التعويض والمرجع والمبلغ المعتمد مركزياً.
/// </summary>
public sealed class SupplierReturnSettlement : EntityBase
{
    private SupplierReturnSettlement() { }
    public SupplierReturnCompensationMethod CompensationMethod { get; private set; }
    public decimal? SettlementAmount { get; private set; }
    public string? SupplierReference { get; private set; }
    public DateTime SettledAtUtc { get; private set; }
    public Guid ConfirmedByUserId { get; private set; }
    internal static SupplierReturnSettlement Create(SupplierReturnCompensationMethod method, decimal? amount, string? reference, DateTime atUtc, Guid actorId)
    {
        if (!Enum.IsDefined(method)) throw new ArgumentOutOfRangeException(nameof(method));
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (method is SupplierReturnCompensationMethod.Refund or SupplierReturnCompensationMethod.CreditNote && (!amount.HasValue || amount <= 0))
            throw new ArgumentException("Refund and credit-note settlements require a positive amount.", nameof(amount));
        if (reference?.Length > 150) throw new ArgumentOutOfRangeException(nameof(reference));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        if (actorId == Guid.Empty) throw new ArgumentException("Actor identity cannot be empty.", nameof(actorId));
        return new SupplierReturnSettlement { CompensationMethod = method, SettlementAmount = amount, SupplierReference = reference,
            SettledAtUtc = atUtc, ConfirmedByUserId = actorId };
    }
}

/// <summary>
/// جذر إرجاع المورد المركزي؛ يملك الموافقة والتسوية، بينما يسجل Branch التحضير والتسليم المادي.
/// </summary>
public sealed class SupplierReturn : AggregateRoot
{
    private readonly List<SupplierReturnLine> _lines = [];
    private readonly List<SupplierReturnEvent> _events = [];
    private SupplierReturn() { }
    public Guid SupplierId { get; private set; }
    public Guid SourceBranchId { get; private set; }
    public Guid PurchaseReceiptId { get; private set; }
    public SupplierReturnStatus Status { get; private set; } = SupplierReturnStatus.Requested;
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public string? CentralSupplierAgreementReference { get; private set; }
    public SupplierReturnSettlement? Settlement { get; private set; }
    public IReadOnlyCollection<SupplierReturnLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<SupplierReturnEvent> Events => _events.AsReadOnly();

    public static SupplierReturn Create(Guid supplierId, Guid sourceBranchId, Guid purchaseReceiptId, Guid requestedByEmployeeId,
        DateTime requestedAtUtc)
    {
        Identity(supplierId, nameof(supplierId)); Identity(sourceBranchId, nameof(sourceBranchId));
        Identity(purchaseReceiptId, nameof(purchaseReceiptId)); Identity(requestedByEmployeeId, nameof(requestedByEmployeeId));
        Utc(requestedAtUtc, nameof(requestedAtUtc));
        return new SupplierReturn { SupplierId = supplierId, SourceBranchId = sourceBranchId, PurchaseReceiptId = purchaseReceiptId,
            RequestedByEmployeeId = requestedByEmployeeId, RequestedAtUtc = requestedAtUtc };
    }
    public void AddLine(Guid receiptLineId, Guid inventoryBatchId, Guid productId, Guid productUnitId, decimal quantity,
        decimal unitCostSnapshot, SupplierReturnReason reason, string? reasonDetails = null)
    {
        if (Status != SupplierReturnStatus.Requested) throw new InvalidOperationException("Return lines are immutable after Central review begins.");
        if (_lines.Any(x => x.PurchaseReceiptLineId == receiptLineId)) throw new InvalidOperationException("A receipt line can appear only once in a supplier return.");
        _lines.Add(SupplierReturnLine.Create(receiptLineId, inventoryBatchId, productId, productUnitId, quantity, unitCostSnapshot, reason, reasonDetails));
    }
    public void BeginReview()
    {
        if (Status != SupplierReturnStatus.Requested || _lines.Count == 0) throw new InvalidOperationException("A return with at least one line is required before review.");
        Status = SupplierReturnStatus.UnderReview;
    }
    public void Approve(Guid actorUserId, DateTime atUtc, string? supplierAgreementReference = null)
    {
        if (Status != SupplierReturnStatus.UnderReview) throw new InvalidOperationException("Only a return under review can be approved.");
        Identity(actorUserId, nameof(actorUserId)); Utc(atUtc, nameof(atUtc));
        if (atUtc < RequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        if (supplierAgreementReference?.Length > 200) throw new ArgumentOutOfRangeException(nameof(supplierAgreementReference));
        ApprovedByUserId = actorUserId; ApprovedAtUtc = atUtc; CentralSupplierAgreementReference = supplierAgreementReference;
        Status = SupplierReturnStatus.Approved;
    }
    public void Reject(Guid actorUserId, DateTime atUtc, string reason)
    {
        if (Status != SupplierReturnStatus.UnderReview) throw new InvalidOperationException("Only a return under review can be rejected.");
        Identity(actorUserId, nameof(actorUserId)); Utc(atUtc, nameof(atUtc)); Required(reason, 1000, nameof(reason));
        if (atUtc < RequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        Status = SupplierReturnStatus.Rejected;
    }
    public void RecordBranchEvent(SupplierReturnEventType type, Guid actorEmployeeId, DateTime atUtc, string? notes = null, string? documentReference = null)
    {
        var record = SupplierReturnEvent.Create(type, actorEmployeeId, atUtc, notes, documentReference);
        if (_events.Count > 0 && record.OccurredAtUtc < _events[^1].OccurredAtUtc)
            throw new ArgumentOutOfRangeException(nameof(atUtc));
        var nextStatus = Status;
        if (type == SupplierReturnEventType.Prepared)
        {
            if (Status != SupplierReturnStatus.Approved) throw new InvalidOperationException("Physical preparation requires prior Central approval.");
            if (!ApprovedAtUtc.HasValue || atUtc < ApprovedAtUtc.Value) throw new ArgumentOutOfRangeException(nameof(atUtc));
            nextStatus = SupplierReturnStatus.Prepared;
        }
        else if (type == SupplierReturnEventType.HandedOver)
        {
            if (Status != SupplierReturnStatus.Prepared) throw new InvalidOperationException("Physical handover requires a prepared return.");
            nextStatus = SupplierReturnStatus.HandedOver;
        }
        else if (type == SupplierReturnEventType.SupplierResponse)
        {
            if (Status != SupplierReturnStatus.HandedOver) throw new InvalidOperationException("Supplier response can be recorded only after handover.");
        }
        else if (type == SupplierReturnEventType.Completed)
        {
            var settlement = Settlement;
            if (Status != SupplierReturnStatus.Settled || settlement is null)
                throw new InvalidOperationException("Supplier-return completion requires confirmed settlement.");
            if (atUtc < settlement.SettledAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        }
        Status = nextStatus;
        _events.Add(record);
    }
    public void Settle(SupplierReturnCompensationMethod method, decimal? amount, string? supplierReference, DateTime settledAtUtc, Guid actorUserId)
    {
        if (Status != SupplierReturnStatus.HandedOver) throw new InvalidOperationException("Supplier compensation cannot be settled before physical handover.");
        if (_events.Count > 0 && settledAtUtc < _events[^1].OccurredAtUtc) throw new ArgumentOutOfRangeException(nameof(settledAtUtc));
        Settlement = SupplierReturnSettlement.Create(method, amount, supplierReference, settledAtUtc, actorUserId);
        Status = SupplierReturnStatus.Settled;
    }
    public void Close()
    {
        if (Status != SupplierReturnStatus.Settled) throw new InvalidOperationException("Only a settled supplier return can be closed.");
        Status = SupplierReturnStatus.Closed;
    }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
