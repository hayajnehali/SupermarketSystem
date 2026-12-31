using Branch.Domain.Procurement.PurchaseReceipts;

namespace Branch.Application.Procurement.PurchaseReceipts.DTOs;

/// <summary>استلام في قائمة البحث.</summary>
public sealed record PurchaseReceiptSummaryResponse(
    Guid Id, Guid PurchaseOrderId, string? PurchaseOrderNumber, string? SupplierName, string? DeliveryNoteNumber,
    DateTime ReceivedAtUtc, PurchaseReceiptStatus Status);
