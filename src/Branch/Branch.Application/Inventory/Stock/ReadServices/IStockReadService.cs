using Branch.Application.Inventory.Stock.DTOs;
using Branch.Application.Inventory.Stock.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.Stock.ReadServices;

/// <summary>Read-only queries on the current stock.</summary>
public interface IStockReadService
{
    /// <summary>Products that have a balance, with their totals.</summary>
    Task<Result<PagedResult<ProductStockResponse>>> SearchAsync(StockFilter filter, CancellationToken cancellationToken);

    /// <summary>The batches of one product by location, in the order in which they should be issued.</summary>
    /// <param name="productId">The Central identity of the product.</param>
    /// <param name="includeCosts">False leaves the unit costs empty.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<Result<IReadOnlyList<BatchStockResponse>>> GetBatchesAsync(Guid productId, bool includeCosts, CancellationToken cancellationToken);
}
