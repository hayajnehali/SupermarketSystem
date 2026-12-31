using Branch.Domain.Procurement.PurchaseReceipts;

namespace Branch.Application.Procurement.PurchaseReceipts.DTOs;

/// <summary>استلام كامل مع بنوده وقرار الزيادة.</summary>
public sealed record PurchaseReceiptResponse(
    Guid Id, Guid PurchaseOrderId, string? PurchaseOrderNumber, Guid SupplierId, string? SupplierName, string? DeliveryNoteNumber,
    DateTime ReceivedAtUtc, Guid ReceivedByEmployeeId, PurchaseReceiptStatus Status, DateTime? ExcessDecidedAtUtc,
    DateTime? ExcessReturnedAtUtc, IReadOnlyList<PurchaseReceiptLineResponse> Lines);
