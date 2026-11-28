using Central.Application.ProductCatalog.Interfaces;
using Central.Domain.ProductCatalog;
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Central.Infrastructure.ProductCatalog.Repositories;

/// <summary>
/// ينفّذ استعلامات EF Core الخاصة بـ Product Aggregate، بما فيها التحقق من تفرّد SKU وفق Collation قاعدة البيانات، ويفوّض عمليات التخزين للمستودع العام.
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
