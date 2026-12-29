using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.InventoryBatches;

/// <summary>
/// جذر دفعة مخزنية ذات تكلفة فعلية ثابتة، تشير إليها الأرصدة والحركات والعزل بهويتها؛ يحتفظ بمصدر الاستلام والكمية الأصلية وتاريخ الصلاحية، ويدير انتقالات دورة حياتها وفق إجمالي أرصدتها.
/// </summary>
public sealed class InventoryBatch : AggregateRoot
{
    private InventoryBatch()
    {
    }

    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? SourcePurchaseReceiptLineId { get; private set; }
    public Guid? SourceStockTransferLineId { get; private set; }
    public Guid? SourceStockTransferReceiptLineId { get; private set; }
    public Guid? SourceStocktakeVarianceDecisionAllocationId { get; private set; }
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
    /// ينشئ دفعة جديدة بعد التحقق من هويات المنتج والوحدة والمستودع والكمية والتكلفة ومتطلبات تتبع الصلاحية ومصدرها.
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
        Guid? sourceStockTransferLineId = null,
        Guid? sourceStockTransferReceiptLineId = null,
        Guid? sourceStocktakeVarianceDecisionAllocationId = null)
    {
        EnsureIdentity(productId, nameof(productId));
        EnsureIdentity(productUnitId, nameof(productUnitId));
        EnsureIdentity(warehouseId, nameof(warehouseId));
        EnsureUtc(receivedAtUtc, nameof(receivedAtUtc));

        if (originalQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(originalQuantity), "Original quantity must be positive.");
        if (unitCost < 0)
            throw new ArgumentOutOfRangeException(nameof(unitCost), "Unit cost cannot be negative.");
        if (requiresExpiryTracking && expiryDate is null)
            throw new ArgumentException("Expiry date is required for expiry-tracked products.", nameof(expiryDate));
        if (batchCode is { Length: > 80 })
            throw new ArgumentOutOfRangeException(nameof(batchCode), "Batch code cannot exceed 80 characters.");

        EnsureOptionalIdentity(sourcePurchaseReceiptLineId, nameof(sourcePurchaseReceiptLineId));
        EnsureOptionalIdentity(sourceStockTransferLineId, nameof(sourceStockTransferLineId));
        EnsureOptionalIdentity(sourceStockTransferReceiptLineId, nameof(sourceStockTransferReceiptLineId));
        EnsureOptionalIdentity(sourceStocktakeVarianceDecisionAllocationId, nameof(sourceStocktakeVarianceDecisionAllocationId));

        if ((sourceStockTransferReceiptLineId is null) != (sourceStockTransferLineId is null))
            throw new ArgumentException("A transfer-sourced batch must identify both its transfer line and its receipt installment.",
                nameof(sourceStockTransferReceiptLineId));

        if (sourcePurchaseReceiptLineId is not null
            && (sourceStockTransferLineId is not null || sourceStockTransferReceiptLineId is not null))
            throw new ArgumentException("A batch cannot originate from both a purchase receipt and a stock transfer.",
                nameof(sourcePurchaseReceiptLineId));

        if (sourceStocktakeVarianceDecisionAllocationId is not null
            && (sourcePurchaseReceiptLineId is not null
                || sourceStockTransferLineId is not null
                || sourceStockTransferReceiptLineId is not null))
            throw new ArgumentException("A stocktake adjustment batch cannot also have a purchase or transfer receipt source.",
                nameof(sourceStocktakeVarianceDecisionAllocationId));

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
            SourceStockTransferReceiptLineId = sourceStockTransferReceiptLineId,
            SourceStocktakeVarianceDecisionAllocationId = sourceStocktakeVarianceDecisionAllocationId,
            Status = InventoryBatchStatus.Active
        };
    }

    /// <summary>
    /// يحول حالة الدفعة إلى Quarantined فقط عندما تكون كل كميتها الفعلية في جميع المواقع معزولة بالكامل.
    /// يجب تمرير الإجماليات المحسوبة داخل معاملة Branch التي تغيّر أرصدة العزل.
    /// </summary>
    public void MarkFullyQuarantined(
        decimal totalOnHand,
        decimal totalReserved,
        decimal totalQuarantined,
        decimal totalOtherUnavailable)
    {
        EnsureStatus(InventoryBatchStatus.Active);
        ValidateTotals(totalOnHand, totalReserved, totalQuarantined, totalOtherUnavailable);

        if (totalOnHand <= 0
            || totalQuarantined != totalOnHand
            || totalReserved != 0
            || totalOtherUnavailable != 0)
            throw new InvalidOperationException("A batch is Quarantined only when all physical quantity is quarantined.");

        Status = InventoryBatchStatus.Quarantined;
    }

    /// <summary>
    /// يعيد الدفعة من Quarantined إلى Active عند بقاء كمية غير معزولة، أو يحولها إلى Expired وفق تاريخ الفرع المحلي.
    /// يجب أن تعكس الإجماليات الحالة النهائية لكل المواقع داخل معاملة واحدة.
    /// </summary>
    public void RestoreAfterQuarantineRelease(
        decimal totalOnHand,
        decimal totalQuarantined,
        DateOnly branchLocalBusinessDate)
    {
        if (Status is not (InventoryBatchStatus.Quarantined or InventoryBatchStatus.Expired))
            throw new InvalidOperationException("Only a Quarantined or Expired batch can complete a quarantine release.");
        var wasExpired = Status == InventoryBatchStatus.Expired;
        ValidateTotals(totalOnHand, 0m, totalQuarantined, 0m);

        if (totalOnHand <= 0)
            throw new InvalidOperationException("A zero-balance batch must be marked Depleted, not restored to Active.");
        if (totalQuarantined >= totalOnHand)
            throw new InvalidOperationException("The batch remains fully quarantined.");

        if (wasExpired || (ExpiryDate is not null && branchLocalBusinessDate > ExpiryDate.Value))
        {
            Status = InventoryBatchStatus.Expired;
            return;
        }

        Status = InventoryBatchStatus.Active;
    }

    /// <summary>
    /// يثبت انتهاء صلاحية الدفعة باستخدام تاريخ العمل المحلي للفرع، وليس تاريخ UTC؛ تبقى غير صالحة للصرف حتى لو لم تُحدّث حالتها بعد.
    /// </summary>
    public void MarkExpired(DateOnly branchLocalBusinessDate)
    {
        if (Status == InventoryBatchStatus.Expired)
            return;
        if (Status is not (InventoryBatchStatus.Active or InventoryBatchStatus.Quarantined))
            throw new InvalidOperationException("Only an Active or Quarantined batch can become Expired.");
        if (ExpiryDate is null || branchLocalBusinessDate <= ExpiryDate.Value)
            throw new InvalidOperationException("A batch expires only after its Branch-local expiry date.");

        Status = InventoryBatchStatus.Expired;
    }

    /// <summary>
    /// يثبت نفاد الدفعة بعد التحقق من أن إجمالي OnHand والحجوزات والعزل والكميات غير المتاحة يساوي صفراً في جميع المواقع.
    /// يجب حساب الإجماليات تحت معاملة Branch نفسها التي تسجل آخر حركة.
    /// </summary>
    public void MarkDepleted(
        decimal totalOnHand,
        decimal totalReserved,
        decimal totalQuarantined,
        decimal totalOtherUnavailable)
    {
        if (Status == InventoryBatchStatus.Closed)
            throw new InvalidOperationException("A Closed batch cannot change state.");
        ValidateTotals(totalOnHand, totalReserved, totalQuarantined, totalOtherUnavailable);

        if (totalOnHand != 0 || totalReserved != 0 || totalQuarantined != 0 || totalOtherUnavailable != 0)
            throw new InvalidOperationException("A batch is Depleted only when all quantities across all locations are zero.");

        Status = InventoryBatchStatus.Depleted;
    }

    /// <summary>
    /// يغلق الدفعة نهائياً بعد نفادها وتسوية جميع الحجوزات والعزلات والطلبات المرتبطة بها؛ لا يمكن إعادة فتحها.
    /// </summary>
    public void Close(bool hasOpenWorkflow)
    {
        if (Status == InventoryBatchStatus.Closed)
            return;
        if (Status != InventoryBatchStatus.Depleted)
            throw new InvalidOperationException("Only a Depleted batch can be Closed.");
        if (hasOpenWorkflow)
            throw new InvalidOperationException("A batch with an open reservation, quarantine, disposal, receipt or stocktake workflow cannot be Closed.");

        Status = InventoryBatchStatus.Closed;
    }

    private void EnsureStatus(InventoryBatchStatus expected)
    {
        if (Status != expected)
            throw new InvalidOperationException($"Batch must be in {expected} status to perform this operation.");
    }

    private static void ValidateTotals(
        decimal totalOnHand,
        decimal totalReserved,
        decimal totalQuarantined,
        decimal totalOtherUnavailable)
    {
        if (totalOnHand < 0 || totalReserved < 0 || totalQuarantined < 0 || totalOtherUnavailable < 0)
            throw new ArgumentOutOfRangeException(nameof(totalOnHand), "Inventory totals cannot be negative.");

        if (totalReserved + totalQuarantined + totalOtherUnavailable > totalOnHand)
            throw new InvalidOperationException("Unavailable inventory buckets cannot exceed OnHand quantity.");
    }

    private static void EnsureIdentity(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Identifier cannot be empty.", parameterName);
    }

    private static void EnsureOptionalIdentity(Guid? value, string parameterName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Identifier cannot be empty when provided.", parameterName);
    }

    private static void EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Received time must be UTC.", parameterName);
    }
}
