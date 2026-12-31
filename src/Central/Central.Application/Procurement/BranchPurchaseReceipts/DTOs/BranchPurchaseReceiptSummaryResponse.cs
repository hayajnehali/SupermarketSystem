using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Procurement.BranchPurchaseReceipts.DTOs;

/// <summary>استلام فرع في قائمة البحث.</summary>
public sealed record BranchPurchaseReceiptSummaryResponse(
    Guid PurchaseReceiptId, Guid BranchId, LocalizedString BranchName, Guid PurchaseOrderId, string PurchaseOrderNumber, string SupplierName,
    string? DeliveryNoteNumber, DateTime ReceivedAtUtc, bool AwaitsDecision, bool HasOrderConflict);
