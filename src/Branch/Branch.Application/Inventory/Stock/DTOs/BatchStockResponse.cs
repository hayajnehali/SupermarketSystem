using Branch.Domain.Inventory.InventoryBatches;

namespace Branch.Application.Inventory.Stock.DTOs;

/// <summary>رصيد دفعة واحدة في موقع واحد؛ التكلفة فارغة لمن لا يملك صلاحية رؤيتها.</summary>
public sealed record BatchStockResponse(
    Guid InventoryBatchId, string? BatchCode, DateOnly? ExpiryDate, bool IsExpired, DateTime ReceivedAtUtc, InventoryBatchStatus Status,
    Guid WarehouseLocationId, string LocationCode, string LocationName, bool IsSellableLocation, decimal OnHandQuantity,
    decimal ReservedQuantity, decimal QuarantinedQuantity, decimal OtherUnavailableQuantity, decimal AvailableQuantity, decimal? UnitCost);
