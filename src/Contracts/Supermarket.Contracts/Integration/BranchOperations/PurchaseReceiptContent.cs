namespace Supermarket.Contracts.Integration.BranchOperations;

/// <summary>
/// استلام فعلي حدث في الفرع مقابل نسخة محددة من أمر الشراء؛ الكميات بوحدة بند الأمر.
/// </summary>
/// <param name="ExcessReturnedAtUtc">When the refused excess was handed back to the supplier.</param>
public sealed record PurchaseReceiptContent(
    Guid PurchaseReceiptId,
    Guid PurchaseOrderId,
    int PurchaseOrderRevisionNumber,
    string? DeliveryNoteNumber,
    DateTime ReceivedAtUtc,
    Guid ReceivedByEmployeeId,
    DateTime? ExcessReturnedAtUtc,
    IReadOnlyList<PurchaseReceiptLineContent> Lines);

/// <summary>One received batch. The excess is the part above what was still outstanding.</summary>
public sealed record PurchaseReceiptLineContent(
    Guid PurchaseReceiptLineId,
    Guid PurchaseOrderLineId,
    Guid ProductId,
    Guid ProductUnitId,
    decimal ReceivedQuantity,
    decimal ExcessQuantity,
    decimal UnitCost,
    DateOnly? ExpiryDate,
    string? BatchCode);
