using Central.Domain.ProductCatalog.ProductCategories;

namespace Central.Application.ProductCatalog.ProductCategories.Repositories;

/// <summary>Persistence contract for the ProductCategory aggregate root.</summary>
public interface IProductCategoryRepository
{
    Task<ProductCategory?> GetByIdAsync(Guid categoryId, CancellationToken cancellationToken);
    Task<bool> ExistsByCodeAsync(string categoryCode, CancellationToken cancellationToken);
    Task<bool> IsActiveByIdAsync(Guid categoryId, CancellationToken cancellationToken);
    void Add(ProductCategory category);
}
