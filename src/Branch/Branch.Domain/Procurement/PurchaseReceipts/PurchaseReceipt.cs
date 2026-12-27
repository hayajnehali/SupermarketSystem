using Supermarket.Domain.Shared.Entities;
namespace Branch.Domain.Procurement.PurchaseReceipts;

public enum PurchaseReceiptStatus : byte { Draft = 1, Submitted = 2, PartiallyApproved = 3, Approved = 4, Rejected = 5 }

/// <summary>
/// بند استلام فعلي يمثل دفعة مورد مستقلة ويحفظ كميتها وتكلفتها وتاريخ صلاحيتها.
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
    public decimal AcceptedQuantity { get; private set; }
    public decimal ExcessQuantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }

    internal static PurchaseReceiptLine Create(Guid purchaseReceiptId, Guid? poLineId, Guid productId, Guid unitId, decimal? orderedQuantity,
        decimal receivedQuantity, decimal unitCost, DateOnly? expiryDate, bool exceptional)
    {
        if (poLineId == Guid.Empty || productId == Guid.Empty || unitId == Guid.Empty) throw new ArgumentException("Optional PO line and product/unit identities must be valid.");
        if (!poLineId.HasValue && !exceptional) throw new InvalidOperationException("A receipt line without a purchase-order line requires an exceptional receipt.");
        if (orderedQuantity < 0 || (orderedQuantity.HasValue && orderedQuantity <= 0)) throw new ArgumentOutOfRangeException(nameof(orderedQuantity));
        if (receivedQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(receivedQuantity));
        if (unitCost < 0) throw new ArgumentOutOfRangeException(nameof(unitCost));
        var excess = orderedQuantity.HasValue ? Math.Max(0m, receivedQuantity - orderedQuantity.Value) : 0m;
        return new PurchaseReceiptLine { PurchaseReceiptId = purchaseReceiptId, PurchaseOrderLineId = poLineId, ProductId = productId, ProductUnitId = unitId,
            OrderedQuantitySnapshot = orderedQuantity, ReceivedQuantity = receivedQuantity, UnitCost = unitCost,
            ExpiryDate = expiryDate, ExcessQuantity = excess };
    }
    internal void ApplyAcceptedQuantity(decimal acceptedQuantity)
    {
        if (acceptedQuantity < 0 || acceptedQuantity > ReceivedQuantity) throw new ArgumentOutOfRangeException(nameof(acceptedQuantity));
        AcceptedQuantity = acceptedQuantity;
    }
}

/// <summary>
/// جذر استلام المشتريات في Branch؛ يسجل نية الاستلام والكمية الفعلية، ولا يمنح صلاحية تعديل مخزون Central.
/// </summary>
public sealed class PurchaseReceipt : AggregateRoot
{
    private readonly List<PurchaseReceiptLine> _lines = [];
    private PurchaseReceipt() { }
    public Guid? PurchaseOrderId { get; private set; }
    public Guid SupplierId { get; private set; }
    public Guid SourceBranchId { get; private set; }
    public bool IsExceptionalReceipt { get; private set; }
    public Guid? ExceptionalApprovalId { get; private set; }
    public string? ExceptionalReason { get; private set; }
    public Guid CreatedByEmployeeId { get; private set; }
    public DateTime? ReceivedAtUtc { get; private set; }
    public Guid? ReceivedByEmployeeId { get; private set; }
    public PurchaseReceiptStatus Status { get; private set; } = PurchaseReceiptStatus.Draft;
    public DateTime? SubmittedAtUtc { get; private set; }
    public IReadOnlyCollection<PurchaseReceiptLine> Lines => _lines.AsReadOnly();

    public static PurchaseReceipt CreateDraft(Guid? purchaseOrderId, Guid supplierId, Guid sourceBranchId, bool exceptional,
        string? exceptionalReason, Guid createdByEmployeeId, DateTime createdAtUtc)
    {
        if (purchaseOrderId == Guid.Empty || supplierId == Guid.Empty || sourceBranchId == Guid.Empty || createdByEmployeeId == Guid.Empty)
            throw new ArgumentException("Optional purchase order and required identities must be valid.");
        if (!purchaseOrderId.HasValue && !exceptional) throw new InvalidOperationException("A receipt without a purchase order must be marked exceptional.");
        if (exceptional) { ArgumentException.ThrowIfNullOrWhiteSpace(exceptionalReason); if (exceptionalReason.Length > 500) throw new ArgumentOutOfRangeException(nameof(exceptionalReason)); }
        Utc(createdAtUtc, nameof(createdAtUtc));
        return new PurchaseReceipt { PurchaseOrderId = purchaseOrderId, SupplierId = supplierId, SourceBranchId = sourceBranchId,
            IsExceptionalReceipt = exceptional, ExceptionalReason = exceptionalReason, CreatedByEmployeeId = createdByEmployeeId, CreatedAtUtc = createdAtUtc };
    }
    public void AddLine(Guid? purchaseOrderLineId, Guid productId, Guid productUnitId, decimal? orderedQuantitySnapshot,
        decimal receivedQuantity, decimal unitCost, DateOnly? expiryDate)
    {
        EnsureDraft();
        _lines.Add(PurchaseReceiptLine.Create(Id, purchaseOrderLineId, productId, productUnitId, orderedQuantitySnapshot,
            receivedQuantity, unitCost, expiryDate, IsExceptionalReceipt));
    }
    public void ApplyExceptionalApproval(Guid approvalId)
    {
        EnsureDraft(); if (!IsExceptionalReceipt) throw new InvalidOperationException("This is not an exceptional receipt.");
        if (approvalId == Guid.Empty) throw new ArgumentException("Approval identity cannot be empty.", nameof(approvalId));
        if (ExceptionalApprovalId.HasValue) throw new InvalidOperationException("Exceptional approval is already recorded.");
        ExceptionalApprovalId = approvalId;
    }
    public void RecordPhysicalReceipt(DateTime receivedAtUtc, Guid receivedByEmployeeId)
    {
        EnsureDraft();
        if (IsExceptionalReceipt && !ExceptionalApprovalId.HasValue)
            throw new InvalidOperationException("Central exceptional-receipt approval is required before physical acceptance.");
        Utc(receivedAtUtc, nameof(receivedAtUtc));
        if (receivedAtUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(receivedAtUtc));
        if (receivedByEmployeeId == Guid.Empty) throw new ArgumentException("Receiving employee identity cannot be empty.", nameof(receivedByEmployeeId));
        if (ReceivedAtUtc.HasValue) throw new InvalidOperationException("Physical receipt is already recorded.");
        ReceivedAtUtc = receivedAtUtc; ReceivedByEmployeeId = receivedByEmployeeId;
    }
    public void Submit(DateTime submittedAtUtc)
    {
        EnsureDraft();
        if (_lines.Count == 0) throw new InvalidOperationException("A purchase receipt requires at least one line.");
        if (!ReceivedAtUtc.HasValue || !ReceivedByEmployeeId.HasValue) throw new InvalidOperationException("Physical receipt must be recorded before submission.");
        if (IsExceptionalReceipt && !ExceptionalApprovalId.HasValue) throw new InvalidOperationException("Central exceptional-receipt approval is required before submission.");
        Utc(submittedAtUtc, nameof(submittedAtUtc)); if (submittedAtUtc < ReceivedAtUtc) throw new ArgumentOutOfRangeException(nameof(submittedAtUtc));
        SubmittedAtUtc = submittedAtUtc; Status = PurchaseReceiptStatus.Submitted;
    }
    public void ApplyCentralApproval(IReadOnlyDictionary<Guid, decimal> acceptedQuantities)
    {
        if (Status is not (PurchaseReceiptStatus.Submitted or PurchaseReceiptStatus.PartiallyApproved))
            throw new InvalidOperationException("Receipt is not awaiting Central approval.");
        ArgumentNullException.ThrowIfNull(acceptedQuantities);
        if (acceptedQuantities.Count != _lines.Count || _lines.Any(line => !acceptedQuantities.ContainsKey(line.Id)))
            throw new ArgumentException("Central approval must decide every receipt line.", nameof(acceptedQuantities));
        if (acceptedQuantities.Any(pair => pair.Value < 0 || pair.Value > _lines.Single(line => line.Id == pair.Key).ReceivedQuantity))
            throw new ArgumentOutOfRangeException(nameof(acceptedQuantities));
        foreach (var line in _lines) line.ApplyAcceptedQuantity(acceptedQuantities[line.Id]);
        var totalAccepted = _lines.Sum(x => x.AcceptedQuantity);
        Status = totalAccepted == 0 ? PurchaseReceiptStatus.Rejected :
            _lines.All(x => x.AcceptedQuantity == x.ReceivedQuantity) ? PurchaseReceiptStatus.Approved : PurchaseReceiptStatus.PartiallyApproved;
    }
    private void EnsureDraft() { if (Status != PurchaseReceiptStatus.Draft) throw new InvalidOperationException("A submitted receipt cannot be structurally changed."); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
