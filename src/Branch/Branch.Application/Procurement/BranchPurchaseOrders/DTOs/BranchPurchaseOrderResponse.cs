using Branch.Domain.Procurement.BranchPurchaseOrders;

namespace Branch.Application.Procurement.BranchPurchaseOrders.DTOs;

/// <summary>أمر شراء ببنود آخر نسخة معتمدة وصلت إلى الفرع.</summary>
public sealed record BranchPurchaseOrderResponse(
    Guid PurchaseOrderId, string PurchaseOrderNumber, Guid SupplierId, string SupplierName, DateOnly OrderDate,
    DateOnly? ExpectedDeliveryDate, BranchPurchaseOrderStatus Status, int RevisionNumber, string CurrencyCode,
    IReadOnlyList<BranchPurchaseOrderLineResponse> Lines);
