using Central.Application.ProductCatalog.ProductCategories.Models;
using Central.Domain.ProductCatalog.ProductCategories;

namespace Central.Application.ProductCatalog.ProductCategories.Repositories;

/// <summary>Persistence contract for the ProductCategory aggregate root.</summary>
public interface IProductCategoryRepository
{
    Task<ProductCategory?> GetByIdAsync(Guid categoryId, CancellationToken cancellationToken);
    /// <summary>Checks the code and the optional parent of a new category in one query.</summary>
    Task<NewProductCategoryChecks> CheckNewCategoryAsync(
        string categoryCode, Guid? parentCategoryId, CancellationToken cancellationToken);
    Task<bool> IsActiveByIdAsync(Guid categoryId, CancellationToken cancellationToken);
    void Add(ProductCategory category);
}
