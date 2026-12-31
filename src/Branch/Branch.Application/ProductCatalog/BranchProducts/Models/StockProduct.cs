namespace Branch.Application.ProductCatalog.BranchProducts.Models;

/// <summary>What stock operations need to know about a product. Stock is always counted in the inventory base unit.</summary>
public sealed record StockProduct(
    Guid ProductId, bool IsActive, bool RequiresExpiryTracking, Guid BaseUnitId, byte QuantityPrecision)
{
    /// <summary>A quantity cannot have more decimals than its unit allows (TD-61, decision 8).</summary>
    public bool HasAllowedPrecision(decimal quantity) => decimal.Round(quantity, QuantityPrecision) == quantity;
}
