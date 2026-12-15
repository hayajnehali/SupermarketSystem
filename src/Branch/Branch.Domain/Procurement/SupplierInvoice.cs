using Supermarket.Domain.Shared.Entities;
namespace Branch.Domain.Procurement;

public enum SupplierInvoiceStatus : byte { Draft = 0, Registered = 1, Matching = 2, Discrepancy = 3, Approved = 4, Rejected = 5 }

/// <summary>بند فاتورة المورد؛ يحتفظ بالكمية والسعر والقيمة كما وردت في فاتورة المورد.</summary>
public sealed class SupplierInvoiceLine : EntityBase
{
    private SupplierInvoiceLine() { }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal InvoicedQuantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineAmount { get; private set; }
    internal static SupplierInvoiceLine Create(Guid productId, Guid unitId, decimal quantity, decimal unitPrice, decimal lineAmount)
    {
        if (productId == Guid.Empty || unitId == Guid.Empty) throw new ArgumentException("Product and unit identities are required.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));
        if (lineAmount < 0) throw new ArgumentOutOfRangeException(nameof(lineAmount));
        return new SupplierInvoiceLine { ProductId = productId, ProductUnitId = unitId, InvoicedQuantity = quantity, UnitPrice = unitPrice, LineAmount = lineAmount };
    }
}

/// <summary>جذر تسجيل فاتورة المورد في Branch؛ يحفظ رقم المورد الأصلي دون تطبيعه ويترك المطابقة والاعتماد لـCentral.</summary>
public sealed class SupplierInvoice : AggregateRoot
{
    private readonly List<SupplierInvoiceLine> _lines = [];
    private SupplierInvoice() { }
    public Guid SupplierId { get; private set; }
    public Guid SourceBranchId { get; private set; }
    public string SupplierInvoiceNumber { get; private set; } = string.Empty;
    public string NormalizedSupplierInvoiceNumber { get; private set; } = string.Empty;
    public DateOnly InvoiceDate { get; private set; }
    public string CurrencyCode { get; private set; } = "JOD";
    public decimal Subtotal { get; private set; }
    public decimal TotalAmount { get; private set; }
    public SupplierInvoiceStatus Status { get; private set; } = SupplierInvoiceStatus.Draft;
    public Guid RegisteredByEmployeeId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? RegisteredAtUtc { get; private set; }
    public IReadOnlyCollection<SupplierInvoiceLine> Lines => _lines.AsReadOnly();

    public static SupplierInvoice CreateDraft(Guid supplierId, Guid sourceBranchId, string supplierInvoiceNumber,
        string normalizedSupplierInvoiceNumber, DateOnly invoiceDate, string currencyCode, decimal subtotal,
        decimal totalAmount, Guid registeredByEmployeeId, DateTime createdAtUtc)
    {
        Identity(supplierId, nameof(supplierId)); Identity(sourceBranchId, nameof(sourceBranchId)); Identity(registeredByEmployeeId, nameof(registeredByEmployeeId));
        Required(supplierInvoiceNumber, 80, nameof(supplierInvoiceNumber)); Required(normalizedSupplierInvoiceNumber, 80, nameof(normalizedSupplierInvoiceNumber));
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);
        if (currencyCode.Length != 3 || currencyCode.Any(c => !char.IsAsciiLetter(c))) throw new ArgumentException("Currency code must contain three ASCII letters.", nameof(currencyCode));
        if (subtotal < 0 || totalAmount < 0) throw new ArgumentOutOfRangeException(nameof(subtotal));
        Utc(createdAtUtc, nameof(createdAtUtc));
        return new SupplierInvoice { SupplierId = supplierId, SourceBranchId = sourceBranchId, SupplierInvoiceNumber = supplierInvoiceNumber,
            NormalizedSupplierInvoiceNumber = normalizedSupplierInvoiceNumber, InvoiceDate = invoiceDate, CurrencyCode = currencyCode.ToUpperInvariant(),
            Subtotal = subtotal, TotalAmount = totalAmount, RegisteredByEmployeeId = registeredByEmployeeId, CreatedAtUtc = createdAtUtc };
    }
    public void AddLine(Guid productId, Guid productUnitId, decimal quantity, decimal unitPrice, decimal lineAmount)
    {
        EnsureDraft(); _lines.Add(SupplierInvoiceLine.Create(productId, productUnitId, quantity, unitPrice, lineAmount));
    }
    public void Register(DateTime registeredAtUtc)
    {
        EnsureDraft(); if (_lines.Count == 0) throw new InvalidOperationException("A supplier invoice requires at least one line.");
        if (_lines.Sum(x => x.LineAmount) != Subtotal) throw new InvalidOperationException("Invoice subtotal must equal the sum of its line amounts.");
        Utc(registeredAtUtc, nameof(registeredAtUtc)); if (registeredAtUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(registeredAtUtc));
        RegisteredAtUtc = registeredAtUtc; Status = SupplierInvoiceStatus.Registered;
    }
    private void EnsureDraft() { if (Status != SupplierInvoiceStatus.Draft) throw new InvalidOperationException("A registered supplier invoice is immutable."); }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
