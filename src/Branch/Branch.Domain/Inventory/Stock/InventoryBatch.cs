using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.Stock;

/// <summary>
/// يمثل دفعة مخزنية ذات تكلفة فعلية ثابتة؛ يحتفظ بمصدر الاستلام والكمية الأصلية وتاريخ الصلاحية دون إعادة كتابة بيانات التكلفة التاريخية.
/// </summary>
public sealed class InventoryBatch : EntityBase
{
    private InventoryBatch()
    {
    }

    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? SourcePurchaseReceiptLineId { get; private set; }
    public Guid? SourceStockTransferLineId { get; private set; }
    public string? BatchCode { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public decimal OriginalQuantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public InventoryBatchStatus Status { get; private set; }

    /// <summary>
    /// يحدد أهلية الدفعة للصرف في تاريخ العمل المحلي للفرع؛ تبقى صالحة طوال يوم الانتهاء وتُستبعد ابتداءً من اليوم التالي.
    /// </summary>
    public bool CanBeIssuedOn(DateOnly branchLocalBusinessDate) =>
        Status == InventoryBatchStatus.Active
        && (ExpiryDate is null || ExpiryDate.Value >= branchLocalBusinessDate);

    /// <summary>
    /// ينشئ دفعة جديدة بعد التحقق من هويات المنتج والوحدة والمستودع والكمية والتكلفة ومتطلبات تتبع الصلاحية.
    /// </summary>
    public static InventoryBatch Create(
        Guid productId,
        Guid productUnitId,
        Guid warehouseId,
        DateTime receivedAtUtc,
        decimal originalQuantity,
        decimal unitCost,
        bool requiresExpiryTracking,
        DateOnly? expiryDate = null,
        string? batchCode = null,
        Guid? sourcePurchaseReceiptLineId = null,
        Guid? sourceStockTransferLineId = null)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("Product ID cannot be empty.", nameof(productId));
        if (productUnitId == Guid.Empty)
            throw new ArgumentException("Product unit ID cannot be empty.", nameof(productUnitId));
        if (warehouseId == Guid.Empty)
            throw new ArgumentException("Warehouse ID cannot be empty.", nameof(warehouseId));
        if (receivedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Received time must be UTC.", nameof(receivedAtUtc));
        if (originalQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(originalQuantity), "Original quantity must be positive.");
        if (unitCost < 0)
            throw new ArgumentOutOfRangeException(nameof(unitCost), "Unit cost cannot be negative.");
        if (requiresExpiryTracking && expiryDate is null)
            throw new ArgumentException("Expiry date is required for expiry-tracked products.", nameof(expiryDate));
        if (batchCode is { Length: > 80 })
            throw new ArgumentOutOfRangeException(nameof(batchCode), "Batch code cannot exceed 80 characters.");
        if (sourcePurchaseReceiptLineId == Guid.Empty)
            throw new ArgumentException("Source receipt line ID cannot be empty when provided.", nameof(sourcePurchaseReceiptLineId));
        if (sourceStockTransferLineId == Guid.Empty)
            throw new ArgumentException("Source transfer line ID cannot be empty when provided.", nameof(sourceStockTransferLineId));

        return new InventoryBatch
        {
            ProductId = productId,
            ProductUnitId = productUnitId,
            WarehouseId = warehouseId,
            ReceivedAtUtc = receivedAtUtc,
            OriginalQuantity = originalQuantity,
            UnitCost = unitCost,
            ExpiryDate = expiryDate,
            BatchCode = batchCode,
            SourcePurchaseReceiptLineId = sourcePurchaseReceiptLineId,
            SourceStockTransferLineId = sourceStockTransferLineId,
            Status = InventoryBatchStatus.Active
        };
    }
}
