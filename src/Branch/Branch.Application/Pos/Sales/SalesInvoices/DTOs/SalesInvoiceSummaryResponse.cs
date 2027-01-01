namespace Branch.Application.Pos.Sales.SalesInvoices.DTOs;

/// <summary>فاتورة في قائمة البحث.</summary>
public sealed record SalesInvoiceSummaryResponse(
    Guid Id, string InvoiceNumber, DateTime CompletedAtUtc, Guid CashierShiftId, Guid CashierEmployeeId, decimal TotalAmount);
