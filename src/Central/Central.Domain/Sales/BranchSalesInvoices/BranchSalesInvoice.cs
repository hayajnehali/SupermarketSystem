using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.Sales.BranchSalesInvoices;

/// <summary>
/// بند فاتورة في نسخة المركز، بمبلغه الدقيق وتكلفة دفعاته الفعلية.
/// </summary>
public sealed class BranchSalesInvoiceLine : EntityBase
{
    /// <summary>What every column can store. One value that is too large would stop all invoices of its page.</summary>
    internal const decimal MaxValue = 999_999_999_999m;

    private BranchSalesInvoiceLine() { }
    public Guid BranchSalesInvoiceId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public LocalizedString ProductName { get; private set; } = null!;
    public LocalizedString UnitName { get; private set; } = null!;
    public string UnitCode { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    /// <summary>The same quantity in the inventory base unit.</summary>
    public decimal BaseQuantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal NetLineAmount { get; private set; }
    public decimal CostAmount { get; private set; }
    public bool IsWeightTypedIn { get; private set; }

    internal static BranchSalesInvoiceLine Create(Guid invoiceId, BranchSalesInvoiceItem item)
    {
        InputChecks.EnsureIdentity(item.ProductId, nameof(item.ProductId)); InputChecks.EnsureIdentity(item.ProductUnitId, nameof(item.ProductUnitId));
        InputChecks.EnsureRequiredText(item.Sku, 60, nameof(item.Sku)); InputChecks.EnsureRequiredText(item.UnitCode, 30, nameof(item.UnitCode));
        InputChecks.EnsureMaxLength(item.ProductName.Arabic, 200, nameof(item.ProductName)); InputChecks.EnsureMaxLength(item.ProductName.English, 200, nameof(item.ProductName));
        InputChecks.EnsureMaxLength(item.UnitName.Arabic, 80, nameof(item.UnitName)); InputChecks.EnsureMaxLength(item.UnitName.English, 80, nameof(item.UnitName));
        if (item.Quantity <= 0 || item.BaseQuantity <= 0 || item.UnitPrice < 0 || item.DiscountAmount < 0 || item.NetLineAmount < 0 || item.CostAmount < 0)
            throw new ArgumentException("The quantities or amounts of a line are not valid.", nameof(item));
        if (item.Quantity > MaxValue || item.BaseQuantity > MaxValue || item.UnitPrice > MaxValue || item.NetLineAmount > MaxValue || item.CostAmount > MaxValue)
            throw new ArgumentException("A quantity or amount of a line is too large.", nameof(item));
        return new() { BranchSalesInvoiceId = invoiceId, LineNumber = item.LineNumber, ProductId = item.ProductId, ProductUnitId = item.ProductUnitId,
            Sku = item.Sku, ProductName = item.ProductName, UnitName = item.UnitName, UnitCode = item.UnitCode, Quantity = item.Quantity,
            BaseQuantity = item.BaseQuantity, UnitPrice = item.UnitPrice, DiscountAmount = item.DiscountAmount, NetLineAmount = item.NetLineAmount,
            CostAmount = item.CostAmount, IsWeightTypedIn = item.IsWeightTypedIn };
    }
}

/// <summary>
/// دفعة على فاتورة في نسخة المركز.
/// </summary>
public sealed class BranchInvoicePayment : EntityBase
{
    private BranchInvoicePayment() { }
    public Guid BranchSalesInvoiceId { get; private set; }
    /// <summary>The identity of the payment in the branch.</summary>
    public Guid PaymentTransactionId { get; private set; }
    public Guid PaymentMethodId { get; private set; }
    public decimal Amount { get; private set; }
    public decimal? CashReceivedAmount { get; private set; }

    internal static BranchInvoicePayment Create(Guid invoiceId, BranchInvoicePaymentItem item)
    {
        InputChecks.EnsureIdentity(item.PaymentTransactionId, nameof(item.PaymentTransactionId)); InputChecks.EnsureIdentity(item.PaymentMethodId, nameof(item.PaymentMethodId));
        if (item.Amount is <= 0 or > BranchSalesInvoiceLine.MaxValue || item.CashReceivedAmount is < 0 or > BranchSalesInvoiceLine.MaxValue)
            throw new ArgumentException("The amount of a payment is not valid.", nameof(item));
        return new() { BranchSalesInvoiceId = invoiceId, PaymentTransactionId = item.PaymentTransactionId, PaymentMethodId = item.PaymentMethodId,
            Amount = item.Amount, CashReceivedAmount = item.CashReceivedAmount };
    }
}

/// <summary>
/// جذر نسخة المركز من فاتورة بيع في فرع؛ البيع واقعة لا يغيّرها المركز، وما فيه مشكلة يُعلَّم حتى ينظر فيه موظف (TD-66).
/// </summary>
public sealed class BranchSalesInvoice : AggregateRoot
{
    private readonly List<BranchSalesInvoiceLine> _lines = [];
    private readonly List<BranchInvoicePayment> _payments = [];
    private BranchSalesInvoice() { }

    /// <summary>The identity of the invoice in the branch.</summary>
    public Guid SalesInvoiceId { get; private set; }
    public Guid BranchId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public int SequenceYear { get; private set; }
    public long SequenceNumber { get; private set; }
    public Guid CashierShiftId { get; private set; }
    public Guid CashierEmployeeId { get; private set; }
    public Guid PosDeviceId { get; private set; }
    public DateTime CompletedAtUtc { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public decimal SubtotalAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public SalesInvoiceIssues Issues { get; private set; }
    public DateTime? IssuesResolvedAtUtc { get; private set; }
    public Guid? IssuesResolvedByEmployeeId { get; private set; }
    public string? IssuesResolutionNote { get; private set; }
    public IReadOnlyCollection<BranchSalesInvoiceLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<BranchInvoicePayment> Payments => _payments.AsReadOnly();

    /// <summary>
    /// Stores the sale as it happened. Issues never stop it. Only content that is no invoice at all is refused, for
    /// example one without lines.
    /// </summary>
    /// <param name="foundIssues">What only Central can see in its other records; the amounts are checked here.</param>
    public static BranchSalesInvoice CreateFromBranch(Guid branchId, BranchSalesInvoiceDetails details,
        IReadOnlyCollection<BranchSalesInvoiceItem> items, IReadOnlyCollection<BranchInvoicePaymentItem> payments, SalesInvoiceIssues foundIssues)
    {
        ArgumentNullException.ThrowIfNull(details); ArgumentNullException.ThrowIfNull(items); ArgumentNullException.ThrowIfNull(payments);
        InputChecks.EnsureIdentity(branchId, nameof(branchId)); InputChecks.EnsureIdentity(details.SalesInvoiceId, nameof(details.SalesInvoiceId));
        InputChecks.EnsureIdentity(details.CashierShiftId, nameof(details.CashierShiftId)); InputChecks.EnsureIdentity(details.CashierEmployeeId, nameof(details.CashierEmployeeId));
        InputChecks.EnsureIdentity(details.PosDeviceId, nameof(details.PosDeviceId)); InputChecks.EnsureRequiredText(details.InvoiceNumber, 40, nameof(details.InvoiceNumber));
        InputChecks.EnsureRequiredText(details.CurrencyCode, 3, nameof(details.CurrencyCode)); InputChecks.EnsureUtc(details.CompletedAtUtc, nameof(details.CompletedAtUtc));
        if (details.SubtotalAmount is < 0 or > BranchSalesInvoiceLine.MaxValue || details.DiscountAmount is < 0 or > BranchSalesInvoiceLine.MaxValue
            || details.TotalAmount is < 0 or > BranchSalesInvoiceLine.MaxValue)
            throw new ArgumentException("The totals are not valid.", nameof(details));
        if (items.Count == 0) throw new ArgumentException("An invoice has at least one line.", nameof(items));
        if (items.Select(x => x.LineNumber).Distinct().Count() != items.Count) throw new ArgumentException("A line number appears twice.", nameof(items));

        var invoice = new BranchSalesInvoice { SalesInvoiceId = details.SalesInvoiceId, BranchId = branchId, InvoiceNumber = details.InvoiceNumber,
            SequenceYear = details.SequenceYear, SequenceNumber = details.SequenceNumber, CashierShiftId = details.CashierShiftId,
            CashierEmployeeId = details.CashierEmployeeId, PosDeviceId = details.PosDeviceId, CompletedAtUtc = details.CompletedAtUtc,
            CurrencyCode = details.CurrencyCode, SubtotalAmount = details.SubtotalAmount, DiscountAmount = details.DiscountAmount, TotalAmount = details.TotalAmount };
        invoice._lines.AddRange(items.Select(x => BranchSalesInvoiceLine.Create(invoice.Id, x)));
        invoice._payments.AddRange(payments.Select(x => BranchInvoicePayment.Create(invoice.Id, x)));
        invoice.Issues = foundIssues | (invoice.AmountsMatch() ? SalesInvoiceIssues.None : SalesInvoiceIssues.AmountsDoNotMatch);
        return invoice;
    }

    /// <summary>An employee looked into the issues; the sale itself does not change.</summary>
    public void ResolveIssues(Guid employeeId, string note, DateTime atUtc)
    {
        if (Issues == SalesInvoiceIssues.None || IssuesResolvedAtUtc is not null)
            throw new RuleViolationException("SalesInvoice.NoOpenIssue", "The invoice has no open issue.");
        InputChecks.EnsureIdentity(employeeId, nameof(employeeId)); InputChecks.EnsureRequiredText(note, 1000, nameof(note)); InputChecks.EnsureUtc(atUtc, nameof(atUtc));
        IssuesResolvedByEmployeeId = employeeId; IssuesResolutionNote = note.Trim(); IssuesResolvedAtUtc = atUtc;
    }

    private bool AmountsMatch()
        => _lines.All(x => x.Quantity * x.UnitPrice - x.DiscountAmount == x.NetLineAmount)
            && _lines.Sum(x => x.Quantity * x.UnitPrice) == SubtotalAmount
            && Math.Round(SubtotalAmount - DiscountAmount, 2, MidpointRounding.AwayFromZero) == TotalAmount
            && _payments.Sum(x => x.Amount) == TotalAmount;
}
