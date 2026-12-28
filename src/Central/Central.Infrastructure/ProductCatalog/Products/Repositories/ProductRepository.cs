using Central.Application.ProductCatalog.Products.Models;
using Central.Application.ProductCatalog.Products.Repositories;
using Central.Domain.ProductCatalog.Brands;
using Central.Domain.ProductCatalog.Countries;
using Central.Domain.ProductCatalog.ProductCategories;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.ProductCatalog.Products.Repositories;

/// <summary>
/// يحمّل Product Aggregate للتعديل وينفّذ فحوص الكتابة الخاصة به، ويفوّض عمليات التخزين للمستودع العام.
/// يقرأ التصنيف والعلامة والدولة فقط لفحص مراجع المنتج الجديد في استعلام واحد.
/// </summary>
public sealed class ProductRepository(
    IBaseRepository<Product> repository,
    IBaseRepository<ProductCategory> categories,
    IBaseRepository<Brand> brands,
    IBaseRepository<Country> countries) : IProductRepository
{
    public Task<Product?> GetByIdAsync(Guid productId, ProductParts parts, CancellationToken cancellationToken)
    {
        var query = repository.Query();
        if (parts.HasFlag(ProductParts.Units))
            query = query.Include(x => x.Units);
        if (parts.HasFlag(ProductParts.Barcodes))
            query = query.Include(x => x.Barcodes);
        if (parts.HasFlag(ProductParts.UnitConversions))
            query = query.Include(x => x.UnitConversions);
        if (parts.HasFlag(ProductParts.Components))
            query = query.Include(x => x.Components);
        // A use case needs at most two short lists, so one joined query costs less than several round trips.
        return query.AsSingleQuery().FirstOrDefaultAsync(x => x.Id == productId, cancellationToken);
    }

    public Task<string?> FindSkuByActiveBarcodeAsync(string barcode, CancellationToken cancellationToken)
        => repository.Query()
            .AsNoTracking()
            .Where(x => x.Barcodes.Any(b => b.IsActive && b.Value == barcode))
            .Select(x => x.Sku)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> IsActiveWithUnitAsync(Guid productId, Guid productUnitId, CancellationToken cancellationToken)
        => repository.ExistsAsync(
            x => x.Id == productId
                && x.Status == ProductStatus.Active
                && x.Units.Any(u => u.Id == productUnitId && u.IsActive),
            cancellationToken);

    public Task<bool> ExistsWithUnitAsync(Guid productId, Guid? productUnitId, CancellationToken cancellationToken)
        => repository.ExistsAsync(
            x => x.Id == productId && (productUnitId == null || x.Units.Any(u => u.Id == productUnitId)), cancellationToken);

    public Task<NewProductChecks?> CheckNewProductAsync(
        string sku, Guid categoryId, Guid? brandId, Guid? countryId, CancellationToken cancellationToken)
    {
        var allBrands = brands.Query();
        var allCountries = countries.Query();
        var allProducts = repository.Query();
        return categories.Query().AsNoTracking()
            .Where(x => x.Id == categoryId && x.IsActive)
            .Select(x => new NewProductChecks(
                brandId == null || allBrands.Any(b => b.Id == brandId && b.IsActive),
                countryId == null || allCountries.Any(c => c.Id == countryId && c.IsActive),
                allProducts.Any(p => p.Sku == sku)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public void Add(Product product)
        => repository.Add(product);
}
