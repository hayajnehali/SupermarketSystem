using Central.Application.ProductCatalog.ProductCategories.Models;
using Central.Application.ProductCatalog.ProductCategories.Repositories;
using Central.Domain.ProductCatalog.ProductCategories;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.ProductCatalog.ProductCategories.Repositories;

/// <summary>
/// ينفّذ استعلامات EF Core الخاصة بتصنيفات المنتجات، مثل التحقق من الرمز وحالة التصنيف الأب، عبر المستودع العام.
/// </summary>
public sealed class ProductCategoryRepository(
    IBaseRepository<ProductCategory> repository) : IProductCategoryRepository
{
    public Task<ProductCategory?> GetByIdAsync(Guid categoryId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(categoryId, cancellationToken);

    public async Task<NewProductCategoryChecks> CheckNewCategoryAsync(
        string categoryCode, Guid? parentCategoryId, CancellationToken cancellationToken)
    {
        // At most two rows: the owner of the code and the parent.
        var found = await repository.Query().AsNoTracking()
            .Where(x => x.CategoryCode == categoryCode || x.Id == parentCategoryId)
            .Select(x => new
            {
                HasCode = x.CategoryCode == categoryCode,
                IsAvailableParent = x.Id == parentCategoryId && x.IsActive
            })
            .ToListAsync(cancellationToken);
        return new NewProductCategoryChecks(
            found.Any(x => x.HasCode), parentCategoryId is null || found.Any(x => x.IsAvailableParent));
    }

    public Task<bool> IsActiveByIdAsync(Guid categoryId, CancellationToken cancellationToken)
        => repository.Query()
            .AsNoTracking()
            .AnyAsync(x => x.Id == categoryId && x.IsActive, cancellationToken);

    public void Add(ProductCategory category)
        => repository.Add(category);
}
