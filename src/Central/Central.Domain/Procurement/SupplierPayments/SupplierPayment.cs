using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Procurement.SupplierPayments;

/// <summary>
/// طرق تسجيل دفعة المورد المركزية.
/// </summary>
public enum SupplierPaymentMethod : byte { Cash = 1, BankTransfer = 2, Cheque = 3, Card = 4, OtherApproved = 5 }
/// <summary>
/// حالات دورة حياة دفعة المورد.
/// </summary>
public enum SupplierPaymentStatus : byte { Draft = 1, Approved = 2, Executed = 3, Failed = 4, Reversed = 5 }

/// <summary>
/// تخصيص جزء من دفعة مورد إلى فاتورة واحدة.
/// </summary>
public sealed class SupplierPaymentAllocation : EntityBase
{
    private SupplierPaymentAllocation() { }
    public Guid SupplierInvoiceId { get; private set; }
    public decimal Amount { get; private set; }
    internal static SupplierPaymentAllocation Create(Guid invoiceId, decimal amount, decimal outstanding)
    {
        if (invoiceId == Guid.Empty) throw new ArgumentException("Invoice identity is required.", nameof(invoiceId));
        if (amount <= 0 || outstanding < 0 || amount > outstanding) throw new ArgumentOutOfRangeException(nameof(amount), "Allocation must be positive and within outstanding payable.");
        return new() { SupplierInvoiceId = invoiceId, Amount = amount };
    }
}

/// <summary>
/// جذر دفعة مركزية يملك تخصيصاتها إلى فواتير المورد نفسه.
/// </summary>
public sealed class SupplierPayment : AggregateRoot
{
    private readonly List<SupplierPaymentAllocation> _allocations = [];
    private SupplierPayment() { }
    public Guid SupplierId { get; private set; }
    public string PaymentReference { get; private set; } = string.Empty;
    public decimal PaymentAmount { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public SupplierPaymentMethod Method { get; private set; }
    public SupplierPaymentStatus Status { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? ExecutedByUserId { get; private set; }
    public DateTime? ExecutedAtUtc { get; private set; }
    public IReadOnlyCollection<SupplierPaymentAllocation> Allocations => _allocations.AsReadOnly();
    public static SupplierPayment Create(Guid supplierId, Guid actorId, string reference, decimal amount, string currency, SupplierPaymentMethod method, DateTime atUtc)
    {
        EnsureIdentity(supplierId, nameof(supplierId)); EnsureIdentity(actorId, nameof(actorId)); ArgumentException.ThrowIfNullOrWhiteSpace(reference); if (reference.Length > 100) throw new ArgumentOutOfRangeException(nameof(reference));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount)); if (currency?.Length != 3 || currency.Any(c => !char.IsAsciiLetter(c))) throw new ArgumentException("Currency must contain three ASCII letters.", nameof(currency));
        if (!Enum.IsDefined(method)) throw new ArgumentOutOfRangeException(nameof(method)); EnsureUtc(atUtc, nameof(atUtc));
        return new() { SupplierId = supplierId, CreatedByUserId = actorId, PaymentReference = reference.Trim(), PaymentAmount = amount, CurrencyCode = currency.ToUpperInvariant(), Method = method, Status = SupplierPaymentStatus.Draft };
    }
    public SupplierPaymentAllocation AddAllocation(Guid invoiceId, Guid invoiceSupplierId, decimal amount, decimal outstanding)
    {
        EnsureDraft(); if (invoiceSupplierId != SupplierId) throw new ArgumentException("Invoice supplier must match payment supplier.", nameof(invoiceSupplierId));
        if (_allocations.Any(x => x.SupplierInvoiceId == invoiceId)) throw new InvalidOperationException("An invoice may be allocated once per payment.");
        var allocation = SupplierPaymentAllocation.Create(invoiceId, amount, outstanding); if (_allocations.Sum(x => x.Amount) + amount > PaymentAmount) throw new InvalidOperationException("Allocations cannot exceed payment amount."); _allocations.Add(allocation); return allocation;
    }
    public void Approve(Guid actorId, DateTime atUtc)
    {
        EnsureDraft(); EnsureIdentity(actorId, nameof(actorId)); EnsureUtc(atUtc, nameof(atUtc));
        if (_allocations.Count == 0 || _allocations.Sum(x => x.Amount) != PaymentAmount) throw new InvalidOperationException("Allocations must equal the payment amount before approval.");
        Status = SupplierPaymentStatus.Approved; ApprovedByUserId = actorId; ApprovedAtUtc = atUtc;
    }
    public void Execute(Guid actorId, DateTime atUtc)
    { if (Status != SupplierPaymentStatus.Approved) throw new InvalidOperationException("Only an approved payment can be executed."); EnsureIdentity(actorId, nameof(actorId)); EnsureUtc(atUtc, nameof(atUtc)); if (atUtc < ApprovedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Status = SupplierPaymentStatus.Executed; ExecutedByUserId = actorId; ExecutedAtUtc = atUtc; }
    public void MarkFailed() { if (Status != SupplierPaymentStatus.Approved) throw new InvalidOperationException("Only an approved payment may fail execution."); Status = SupplierPaymentStatus.Failed; }
    public void Reverse(Guid actorId, DateTime atUtc)
    { if (Status != SupplierPaymentStatus.Executed) throw new InvalidOperationException("Only an executed payment can be reversed."); EnsureIdentity(actorId, nameof(actorId)); EnsureUtc(atUtc, nameof(atUtc)); if (atUtc < ExecutedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Status = SupplierPaymentStatus.Reversed; }
    private void EnsureDraft() { if (Status != SupplierPaymentStatus.Draft) throw new InvalidOperationException("Only draft payment allocations can change."); }
    private static void EnsureIdentity(Guid v, string n) { if (v == Guid.Empty) throw new ArgumentException("Identity is required.", n); }
    private static void EnsureUtc(DateTime v, string n) { if (v.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", n); }
}
