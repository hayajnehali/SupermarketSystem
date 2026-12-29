using Supermarket.BuildingBlocks.Paging;

namespace Branch.Application.Inventory.Stock.Filters;

/// <summary>Search criteria for the stock of the branch; the text matches the SKU and both names.</summary>
public sealed class StockFilter : BaseFilter
{
    public string? Search { get; init; }
    public Guid? WarehouseLocationId { get; init; }
}
