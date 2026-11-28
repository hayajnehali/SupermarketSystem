using Central.Application.ProductCatalog.Interfaces;
using Central.Domain.ProductCatalog;
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Central.Infrastructure.ProductCatalog.Repositories;

/// <summary>
/// EF Core query implementation for the Product aggregate.
/// SKU comparisons use the database column's case-insensitive collation.
/// </summary>
public sealed class ProductRepository(
    IBaseRepository<Product> repository) : IProductRepository
{
    public Task<bool> ExistsBySkuAsync(
        string sku,
        CancellationToken cancellationToken)
        => repository.Query()
            .AsNoTracking()
            .AnyAsync(x => x.Sku == sku, cancellationToken);

    public void Add(Product product)
        => repository.Add(product);
}
