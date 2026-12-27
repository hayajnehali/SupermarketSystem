using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Procurement.SupplierInvoiceReviews;

/// <summary>
/// نتيجة المقارنة الثلاثية لسطر فاتورة المورد.
/// </summary>
public enum SupplierInvoiceMatchStatus : byte { Matched = 1, QuantityMismatch = 2, PriceMismatch = 3, OtherMismatch = 4 }
/// <summary>
/// أسباب التباين في مراجعة فاتورة المورد.
/// </summary>
public enum SupplierInvoiceDiscrepancyType : byte { Quantity = 1, Price = 2, MissingReceipt = 3, Other = 4 }
/// <summary>
/// حالات معالجة تباين فاتورة المورد.
/// </summary>
public enum SupplierInvoiceDiscrepancyStatus : byte { Open = 1, AcceptedByCentral = 2, Rejected = 3, Resolved = 4 }

/// <summary>
/// سطر مقارنة بين الفاتورة وأمر الشراء والاستلام.
/// </summary>
public sealed class SupplierInvoiceMatchLine : EntityBase
{
    private SupplierInvoiceMatchLine() { }
    public Guid SupplierInvoiceLineId { get; private set; }
    public Guid PurchaseOrderLineId { get; private set; }
    public Guid PurchaseReceiptLineId { get; private set; }
    public decimal MatchedQuantity { get; private set; }
    public decimal MatchedUnitPrice { get; private set; }
    public SupplierInvoiceMatchStatus Status { get; private set; }
    internal static SupplierInvoiceMatchLine Create(Guid invoiceLineId, Guid orderLineId, Guid receiptLineId, decimal quantity, decimal price, SupplierInvoiceMatchStatus status)
    {
        if (invoiceLineId == Guid.Empty || orderLineId == Guid.Empty || receiptLineId == Guid.Empty) throw new ArgumentException("Match line references are required.");
        if (quantity <= 0 || price < 0) throw new ArgumentOutOfRangeException(nameof(quantity)); if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        return new() { SupplierInvoiceLineId = invoiceLineId, PurchaseOrderLineId = orderLineId, PurchaseReceiptLineId = receiptLineId, MatchedQuantity = quantity, MatchedUnitPrice = price, Status = status };
    }
}

/// <summary>
/// تباين موثق قابل للتسوية ضمن مراجعة فاتورة المورد المركزية.
/// </summary>
public sealed class SupplierInvoiceDiscrepancy : EntityBase
{
    private SupplierInvoiceDiscrepancy() { }
    public Guid? SupplierInvoiceLineId { get; private set; }
    public SupplierInvoiceDiscrepancyType Type { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public SupplierInvoiceDiscrepancyStatus Status { get; private set; }
    public Guid? ResolvedByUserId { get; private set; }
    public DateTime? ResolvedAtUtc { get; private set; }
    public string? ResolutionReason { get; private set; }
    internal static SupplierInvoiceDiscrepancy Create(Guid? lineId, SupplierInvoiceDiscrepancyType type, string description)
    {
        if (lineId == Guid.Empty) throw new ArgumentException("Line identity cannot be empty when supplied.", nameof(lineId)); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        ArgumentException.ThrowIfNullOrWhiteSpace(description); if (description.Length > 1000) throw new ArgumentOutOfRangeException(nameof(description));
        return new() { SupplierInvoiceLineId = lineId, Type = type, Description = description.Trim(), Status = SupplierInvoiceDiscrepancyStatus.Open };
    }
    internal void Resolve(SupplierInvoiceDiscrepancyStatus outcome, Guid actor, DateTime atUtc, string reason)
    {
        if (Status != SupplierInvoiceDiscrepancyStatus.Open) throw new InvalidOperationException("Only an open discrepancy may be resolved.");
        if (outcome is not (SupplierInvoiceDiscrepancyStatus.AcceptedByCentral or SupplierInvoiceDiscrepancyStatus.Rejected or SupplierInvoiceDiscrepancyStatus.Resolved)) throw new ArgumentOutOfRangeException(nameof(outcome));
        if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason));
        Status = outcome; ResolvedByUserId = actor; ResolvedAtUtc = atUtc; ResolutionReason = reason.Trim();
    }
}

/// <summary>
/// استحقاق مالي بموعد ومبلغ مملوك لمراجعة فاتورة المورد.
/// </summary>
public sealed class SupplierInvoiceDueDate : EntityBase
{
    private SupplierInvoiceDueDate() { }
    public DateOnly DueDate { get; private set; }
    public decimal DueAmount { get; private set; }
    internal static SupplierInvoiceDueDate Create(DateOnly dueDate, decimal amount)
    { if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount)); return new() { DueDate = dueDate, DueAmount = amount }; }
}

/// <summary>
/// جذر المراجعة المركزية لفاتورة الفرع مع المقارنات والتباينات والاستحقاقات.
/// </summary>
public sealed class SupplierInvoiceReview : AggregateRoot
{
    private readonly List<SupplierInvoiceMatchLine> _matches = [];
    private readonly List<SupplierInvoiceDiscrepancy> _discrepancies = [];
    private readonly List<SupplierInvoiceDueDate> _dueDates = [];
    private SupplierInvoiceReview() { }
    public Guid SourceInvoiceId { get; private set; }
    public Guid SupplierId { get; private set; }
    public IReadOnlyCollection<SupplierInvoiceMatchLine> Matches => _matches.AsReadOnly();
    public IReadOnlyCollection<SupplierInvoiceDiscrepancy> Discrepancies => _discrepancies.AsReadOnly();
    public IReadOnlyCollection<SupplierInvoiceDueDate> DueDates => _dueDates.AsReadOnly();
    public bool IsApproved { get; private set; }
    public static SupplierInvoiceReview Create(Guid invoiceId, Guid supplierId)
    { if (invoiceId == Guid.Empty || supplierId == Guid.Empty) throw new ArgumentException("Invoice and supplier identities are required."); return new() { SourceInvoiceId = invoiceId, SupplierId = supplierId }; }
    public void AddMatch(Guid invoiceLineId, Guid orderLineId, Guid receiptLineId, decimal quantity, decimal unitPrice, SupplierInvoiceMatchStatus status)
    { EnsurePending(); if (_matches.Any(x => x.SupplierInvoiceLineId == invoiceLineId && x.PurchaseOrderLineId == orderLineId && x.PurchaseReceiptLineId == receiptLineId)) throw new InvalidOperationException("This invoice/order/receipt match already exists."); _matches.Add(SupplierInvoiceMatchLine.Create(invoiceLineId, orderLineId, receiptLineId, quantity, unitPrice, status)); }
    public void AddDiscrepancy(Guid? invoiceLineId, SupplierInvoiceDiscrepancyType type, string description)
    { EnsurePending(); _discrepancies.Add(SupplierInvoiceDiscrepancy.Create(invoiceLineId, type, description)); }
    public void ResolveDiscrepancy(Guid discrepancyId, SupplierInvoiceDiscrepancyStatus outcome, Guid actor, DateTime atUtc, string reason)
    { EnsurePending(); (_discrepancies.SingleOrDefault(x => x.Id == discrepancyId) ?? throw new ArgumentException("Discrepancy is not part of this review.", nameof(discrepancyId))).Resolve(outcome, actor, atUtc, reason); }
    public void AddDueDate(DateOnly dueDate, decimal amount)
    { EnsurePending(); if (_dueDates.Any(x => x.DueDate == dueDate)) throw new InvalidOperationException("A due date can occur once per invoice review."); _dueDates.Add(SupplierInvoiceDueDate.Create(dueDate, amount)); }
    public void Approve()
    { EnsurePending(); if (_matches.Count == 0 || _matches.Any(x => x.Status != SupplierInvoiceMatchStatus.Matched)) throw new InvalidOperationException("Every invoice line must be matched before approval."); if (_discrepancies.Any(x => x.Status == SupplierInvoiceDiscrepancyStatus.Open)) throw new InvalidOperationException("Open discrepancies block invoice approval."); if (_dueDates.Count == 0) throw new InvalidOperationException("An approved invoice requires due dates."); IsApproved = true; }
    private void EnsurePending() { if (IsApproved) throw new InvalidOperationException("An approved invoice review is immutable."); }
}
