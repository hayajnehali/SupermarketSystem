namespace Supermarket.Contracts.Integration.BranchReferenceData;

/// <summary>
/// أمر شراء اعتُمد لهذا الفرع، ببنود آخر نسخة معتمدة منه؛ يصل أيضاً بعد إلغائه حتى يتوقف استلامه.
/// </summary>
/// <param name="Status">The number of the status in Central.</param>
public sealed record PurchaseOrderContent(
    Guid PurchaseOrderId,
    string PurchaseOrderNumber,
    Guid SupplierId,
    string SupplierName,
    DateOnly OrderDate,
    DateOnly? ExpectedDeliveryDate,
    byte Status,
    int RevisionNumber,
    string CurrencyCode,
    IReadOnlyList<PurchaseOrderLineContent> Lines);

/// <summary>An ordered product; the price becomes the cost of the received batch.</summary>
public sealed record PurchaseOrderLineContent(
    Guid PurchaseOrderLineId,
    Guid ProductId,
    Guid ProductUnitId,
    string? SupplierProductCode,
    decimal OrderedQuantity,
    decimal UnitPurchasePrice);
