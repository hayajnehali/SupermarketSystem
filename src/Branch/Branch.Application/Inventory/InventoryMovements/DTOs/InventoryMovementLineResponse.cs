using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Application.Inventory.InventoryMovements.DTOs;

/// <summary>بند حركة؛ التكلفة فارغة لمن لا يملك صلاحية رؤيتها.</summary>
public sealed record InventoryMovementLineResponse(
    Guid ProductId, string? Sku, LocalizedString? ProductName, Guid InventoryBatchId, string? BatchCode, DateOnly? ExpiryDate,
    string? SourceLocationCode, string? DestinationLocationCode, decimal Quantity, decimal? UnitCost);
