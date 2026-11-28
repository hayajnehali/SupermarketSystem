using Central.Application.ProductCatalog.Interfaces;
using Central.Domain.ProductCatalog;
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Central.Infrastructure.ProductCatalog.Repositories;

/// <summary>EF Core query implementation for the ProductCategory aggregate.</summary>
/// <summary>
/// ينفذ استعلامات الوصول إلى Aggregate تصنيف المنتج، بما فيها التحقق من وجود التصنيف ونشاطه.
/// </summary>
public sealed class ProductCategoryRepository(
    IBaseRepository<ProductCategory> repository) : IProductCategoryRepository
{
    public Task<bool> ExistsByCodeAsync(string categoryCode, CancellationToken cancellationToken)
        => repository.Query()
            .AsNoTracking()
            .AnyAsync(x => x.CategoryCode == categoryCode, cancellationToken);

    public Task<bool> IsActiveByIdAsync(Guid categoryId, CancellationToken cancellationToken)
        => repository.Query()
            .AsNoTracking()
            .AnyAsync(x => x.Id == categoryId && x.IsActive, cancellationToken);

    public void Add(ProductCategory category)
        => repository.Add(category);
}
