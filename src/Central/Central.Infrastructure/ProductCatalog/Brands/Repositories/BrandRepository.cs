using Central.Application.ProductCatalog.Brands.Repositories;
using Central.Domain.ProductCatalog.Brands;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.ProductCatalog.Brands.Repositories;

/// <summary>
/// ينفّذ استعلامات EF Core الخاصة بـ Brand Aggregate من خلال المستودع العام، دون الاعتماد مباشرة على سياق قاعدة البيانات أو تنفيذ عملية الحفظ.
/// </summary>
public sealed class BrandRepository(
    IBaseRepository<Brand> repository) : IBrandRepository
{
    public Task<Brand?> GetByIdAsync(Guid brandId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(brandId, cancellationToken);

    public Task<bool> ExistsByCodeAsync(string brandCode, CancellationToken cancellationToken)
        => repository.Query()
            .AsNoTracking()
            .AnyAsync(x => x.BrandCode == brandCode, cancellationToken);

    public void Add(Brand brand) => repository.Add(brand);
}
