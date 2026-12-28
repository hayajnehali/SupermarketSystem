using Central.Domain.Procurement.PurchaseOrders;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Procurement.PurchaseOrders.DTOs;

/// <summary>A purchase order in search results.</summary>
public sealed record PurchaseOrderSummaryResponse(
    Guid Id,
    string PurchaseOrderNumber,
    Guid SupplierId,
    string SupplierName,
    Guid BranchId,
    LocalizedString BranchName,
    DateOnly OrderDate,
    DateOnly? ExpectedDeliveryDate,
    PurchaseOrderStatus Status,
    string CurrencyCode,
    decimal Subtotal);
