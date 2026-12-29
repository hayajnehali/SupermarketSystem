using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Application.Inventory.Stock.DTOs;

/// <summary>
/// مجموع مخزون منتج في الفرع بوحدته الأساسية؛ المتاح يستثني المحجوز والمعزول وغير المتاح والمنتهي.
/// </summary>
public sealed record ProductStockResponse(
    Guid ProductId, string Sku, LocalizedString Name, string UnitCode, decimal OnHandQuantity, decimal ReservedQuantity,
    decimal QuarantinedQuantity, decimal OtherUnavailableQuantity, decimal AvailableQuantity);
