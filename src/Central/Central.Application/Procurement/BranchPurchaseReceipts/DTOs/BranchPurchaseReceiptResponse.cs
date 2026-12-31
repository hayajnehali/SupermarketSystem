using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Procurement.BranchPurchaseReceipts.DTOs;

/// <summary>استلام فرع كامل مع بنوده وقرار المركز في زيادته.</summary>
public sealed record BranchPurchaseReceiptResponse(
    Guid PurchaseReceiptId, Guid BranchId, LocalizedString BranchName, Guid PurchaseOrderId, string PurchaseOrderNumber,
    int PurchaseOrderRevisionNumber, string SupplierName, string? DeliveryNoteNumber, DateTime ReceivedAtUtc, Guid ReceivedByEmployeeId,
    string? ReceivedByName, bool AwaitsDecision, bool HasOrderConflict, DateTime? ExcessDecidedAtUtc, Guid? DecidedByUserId,
    string? DecisionReason, DateTime? ExcessReturnedAtUtc, IReadOnlyList<BranchPurchaseReceiptLineResponse> Lines);
