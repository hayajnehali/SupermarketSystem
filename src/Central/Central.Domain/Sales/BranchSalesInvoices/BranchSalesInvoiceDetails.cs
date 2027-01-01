using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.Sales.BranchSalesInvoices;

/// <summary>
/// رأس الفاتورة كما وصل من الفرع.
/// </summary>
public sealed record BranchSalesInvoiceDetails(
    Guid SalesInvoiceId, string InvoiceNumber, int SequenceYear, long SequenceNumber, Guid CashierShiftId, Guid CashierEmployeeId,
    Guid PosDeviceId, DateTime CompletedAtUtc, string CurrencyCode, decimal SubtotalAmount, decimal DiscountAmount, decimal TotalAmount);

/// <summary>
/// بند فاتورة كما وصل من الفرع.
/// </summary>
public sealed record BranchSalesInvoiceItem(
    int LineNumber, Guid ProductId, Guid ProductUnitId, string Sku, LocalizedString ProductName, LocalizedString UnitName, string UnitCode,
    decimal Quantity, decimal BaseQuantity, decimal UnitPrice, decimal DiscountAmount, decimal NetLineAmount, decimal CostAmount, bool IsWeightTypedIn);

/// <summary>
/// دفعة فاتورة كما وصلت من الفرع.
/// </summary>
public sealed record BranchInvoicePaymentItem(Guid PaymentTransactionId, Guid PaymentMethodId, decimal Amount, decimal? CashReceivedAmount);
