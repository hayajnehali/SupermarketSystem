using Branch.Domain.Procurement.BranchPurchaseOrders;

namespace Branch.Application.Procurement.BranchPurchaseOrders.DTOs;

/// <summary>أمر شراء في قائمة البحث.</summary>
public sealed record BranchPurchaseOrderSummaryResponse(
    Guid PurchaseOrderId, string PurchaseOrderNumber, string SupplierName, DateOnly OrderDate,
    DateOnly? ExpectedDeliveryDate, BranchPurchaseOrderStatus Status);
