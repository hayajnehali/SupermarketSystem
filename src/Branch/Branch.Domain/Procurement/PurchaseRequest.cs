using Supermarket.Domain.Shared.Entities;
namespace Branch.Domain.Procurement;

public enum PurchaseRequestStatus : byte { Submitted = 1, UnderReview = 2, Approved = 3, Rejected = 4, ReturnedForCorrection = 5 }

/// <summary>
/// بند طلب شراء تابع لطلب الفرع؛ يحفظ معرف المنتج والوحدة والكمية المطلوبة.
/// </summary>
public sealed class PurchaseRequestLine : EntityBase
{
    private PurchaseRequestLine() { }
    public Guid PurchaseRequestId { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal RequestedQuantity { get; private set; }
    public string? LineReason { get; private set; }
    internal static PurchaseRequestLine Create(Guid purchaseRequestId, Guid productId, Guid unitId, decimal quantity, string? reason)
    {
        if (purchaseRequestId == Guid.Empty) throw new ArgumentException("Purchase request identity is required.", nameof(purchaseRequestId));
        if (productId == Guid.Empty || unitId == Guid.Empty) throw new ArgumentException("Product and unit identities are required.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        return new PurchaseRequestLine { PurchaseRequestId = purchaseRequestId, ProductId = productId, ProductUnitId = unitId, RequestedQuantity = quantity, LineReason = reason };
    }
}

/// <summary>
/// جذر طلب الشراء في Branch؛ الفرع ينشئ ويرسل الطلب، بينما Central وحده يملك قرار الاعتماد.
/// </summary>
public sealed class PurchaseRequest : AggregateRoot
{
    private readonly List<PurchaseRequestLine> _lines = [];
    private PurchaseRequest() { }
    public byte[] RowVersion { get; private set; } = [];
    public Guid SourceBranchId { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime? SubmittedAtUtc { get; private set; }
    public string? RequestReason { get; private set; }
    public PurchaseRequestStatus? Status { get; private set; }
    public IReadOnlyCollection<PurchaseRequestLine> Lines => _lines.AsReadOnly();

    public static PurchaseRequest CreateDraft(Guid branchId, Guid employeeId, string? reason = null)
    {
        Identity(branchId, nameof(branchId)); Identity(employeeId, nameof(employeeId)); if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        return new PurchaseRequest { SourceBranchId = branchId, RequestedByEmployeeId = employeeId, RequestReason = reason };
    }
    public void AddLine(Guid productId, Guid unitId, decimal quantity, string? reason = null)
    {
        EnsureDraft(); _lines.Add(PurchaseRequestLine.Create(Id, productId, unitId, quantity, reason));
    }
    public void Submit(DateTime submittedAtUtc)
    {
        EnsureDraft(); if (_lines.Count == 0) throw new InvalidOperationException("A purchase request requires at least one line.");
        Utc(submittedAtUtc, nameof(submittedAtUtc)); SubmittedAtUtc = submittedAtUtc; Status = PurchaseRequestStatus.Submitted;
    }
    public void MarkUnderReview()
    {
        if (Status != PurchaseRequestStatus.Submitted) throw new InvalidOperationException("Only a submitted request can enter review.");
        Status = PurchaseRequestStatus.UnderReview;
    }
    public void ApplyCentralDecision(PurchaseRequestStatus decision)
    {
        if (Status is not (PurchaseRequestStatus.Submitted or PurchaseRequestStatus.UnderReview)) throw new InvalidOperationException("Request is not awaiting a Central decision.");
        if (decision is not (PurchaseRequestStatus.Approved or PurchaseRequestStatus.Rejected or PurchaseRequestStatus.ReturnedForCorrection))
            throw new ArgumentOutOfRangeException(nameof(decision));
        Status = decision;
    }
    private void EnsureDraft() { if (Status.HasValue) throw new InvalidOperationException("A submitted purchase request cannot be structurally changed."); }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
