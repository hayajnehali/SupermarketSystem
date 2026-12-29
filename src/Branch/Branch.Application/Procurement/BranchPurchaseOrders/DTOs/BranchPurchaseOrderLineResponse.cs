using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Application.Procurement.BranchPurchaseOrders.DTOs;

/// <summary>
/// بند في أمر الشراء. السعر فارغ لمن لا يملك صلاحية رؤيته، وبيانات المنتج فارغة إذا لم يصل المنتج سليماً إلى الفرع بعد.
/// </summary>
public sealed record BranchPurchaseOrderLineResponse(
    Guid PurchaseOrderLineId, Guid ProductId, string? Sku, LocalizedString? ProductName, Guid ProductUnitId, string? UnitCode,
    string? SupplierProductCode, decimal OrderedQuantity, decimal? UnitPurchasePrice);
