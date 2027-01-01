namespace Branch.Application.Pos.Sales.SalesInvoices.DTOs;

/// <summary>فاتورة كاملة؛ الإجمالي وحده مقرّب إلى منزلتين.</summary>
public sealed record SalesInvoiceResponse(
    Guid Id, string InvoiceNumber, DateTime CompletedAtUtc, Guid CashierShiftId, Guid CashierEmployeeId, Guid PosDeviceId,
    string CurrencyCode, decimal SubtotalAmount, decimal DiscountAmount, decimal TotalAmount,
    IReadOnlyList<SalesInvoiceLineResponse> Lines, IReadOnlyList<InvoicePaymentResponse> Payments);
