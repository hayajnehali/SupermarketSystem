namespace Supermarket.Contracts.Integration.BranchOperations;

/// <summary>
/// فاتورة بيع مكتملة في الفرع كما كانت وقت البيع؛ لا تتغير بعد إرسالها.
/// </summary>
/// <param name="SequenceNumber">Counts every invoice of the year in the branch, so a missing one can be seen.</param>
/// <param name="TotalAmount">What the customer paid: the exact amounts of the lines, rounded once to two decimals.</param>
public sealed record SalesInvoiceContent(
    Guid SalesInvoiceId,
    string InvoiceNumber,
    int SequenceYear,
    long SequenceNumber,
    Guid CashierShiftId,
    Guid CashierEmployeeId,
    Guid PosDeviceId,
    DateTime CompletedAtUtc,
    string CurrencyCode,
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    IReadOnlyList<SalesInvoiceLineContent> Lines,
    IReadOnlyList<SalesInvoicePaymentContent> Payments);

/// <summary>One sold line. The base quantity is in the inventory base unit.</summary>
/// <param name="CostAmount">The real cost of the batches that the line took.</param>
public sealed record SalesInvoiceLineContent(
    int LineNumber,
    Guid ProductId,
    Guid ProductUnitId,
    string Sku,
    string ProductNameAr,
    string ProductNameEn,
    string UnitNameAr,
    string UnitNameEn,
    string UnitCode,
    decimal Quantity,
    decimal BaseQuantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal NetLineAmount,
    decimal CostAmount,
    bool IsWeightTypedIn);

/// <summary>One payment of the invoice; the received cash is empty for other methods.</summary>
public sealed record SalesInvoicePaymentContent(Guid PaymentTransactionId, Guid PaymentMethodId, decimal Amount, decimal? CashReceivedAmount);
