using Branch.Application.ProductCatalog.BranchProducts.Models;
using Branch.Domain.ProductCatalog.BranchProducts;

namespace Branch.Application.ProductCatalog.BranchProducts.Repositories;

/// <summary>Persistence contract for the BranchProduct aggregate root.</summary>
public interface IBranchProductRepository
{
    /// <summary>The known products among these Central identities, complete with their children.</summary>
    Task<IReadOnlyDictionary<Guid, BranchProduct>> GetByProductIdsAsync(
        IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken);

    /// <summary>Null when the product has not arrived from Central.</summary>
    Task<StockProduct?> FindStockProductAsync(Guid productId, CancellationToken cancellationToken);
    void Add(BranchProduct product);
}
