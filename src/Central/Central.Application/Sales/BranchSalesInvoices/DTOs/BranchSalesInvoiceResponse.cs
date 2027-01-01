using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Sales.BranchSalesInvoices.DTOs;

/// <summary>فاتورة فرع كاملة؛ التكلفة الكلية فارغة لمن لا يملك صلاحية رؤيتها.</summary>
public sealed record BranchSalesInvoiceResponse(
    Guid SalesInvoiceId, Guid BranchId, LocalizedString BranchName, string InvoiceNumber, DateTime CompletedAtUtc, Guid CashierShiftId,
    Guid CashierEmployeeId, string? CashierName, Guid PosDeviceId, string? DeviceCode, string CurrencyCode, decimal SubtotalAmount,
    decimal DiscountAmount, decimal TotalAmount, decimal? CostAmount, InvoiceIssuesResponse? Issues,
    IReadOnlyList<BranchSalesInvoiceLineResponse> Lines, IReadOnlyList<BranchInvoicePaymentResponse> Payments);
