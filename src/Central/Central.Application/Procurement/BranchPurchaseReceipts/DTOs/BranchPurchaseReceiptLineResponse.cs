using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Procurement.BranchPurchaseReceipts.DTOs;

/// <summary>بند مستلم بوحدة أمر الشراء.</summary>
public sealed record BranchPurchaseReceiptLineResponse(
    Guid PurchaseReceiptLineId, Guid PurchaseOrderLineId, Guid ProductId, string Sku, LocalizedString ProductName, string UnitCode,
    decimal ReceivedQuantity, decimal ExcessQuantity, decimal? ApprovedExcessQuantity, decimal UnitCost, DateOnly? ExpiryDate, string? BatchCode);
