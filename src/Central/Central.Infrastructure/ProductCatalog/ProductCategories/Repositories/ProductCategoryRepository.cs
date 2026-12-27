using Central.Application.ProductCatalog.ProductCategories.Repositories;
using Central.Domain.ProductCatalog.ProductCategories;
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Central.Infrastructure.ProductCatalog.ProductCategories.Repositories;

/// <summary>
/// ينفّذ استعلامات EF Core الخاصة بتصنيفات المنتجات، مثل التحقق من الرمز وحالة التصنيف الأب، عبر المستودع العام.
/// </summary>
public sealed class ProductCategoryRepository(
    IBaseRepository<ProductCategory> repository) : IProductCategoryRepository
{
    public Task<ProductCategory?> GetByIdAsync(Guid categoryId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(categoryId, cancellationToken);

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
