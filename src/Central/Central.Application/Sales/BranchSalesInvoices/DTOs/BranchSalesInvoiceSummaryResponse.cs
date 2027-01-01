using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Sales.BranchSalesInvoices.DTOs;

/// <summary>فاتورة فرع في قائمة البحث.</summary>
public sealed record BranchSalesInvoiceSummaryResponse(
    Guid SalesInvoiceId, Guid BranchId, LocalizedString BranchName, string InvoiceNumber, DateTime CompletedAtUtc,
    Guid CashierShiftId, Guid CashierEmployeeId, string? CashierName, decimal TotalAmount, bool HasOpenIssues);
