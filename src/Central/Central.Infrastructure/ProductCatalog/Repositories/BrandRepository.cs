using Central.Application.ProductCatalog.Interfaces;
using Central.Domain.ProductCatalog;
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Central.Infrastructure.ProductCatalog.Repositories;

/// <summary>EF Core query implementation for the Brand aggregate.</summary>
/// <summary>
/// ينفّذ استعلامات EF Core الخاصة بـ Brand Aggregate من خلال المستودع العام، دون امتلاك DbContext أو تنفيذ عملية الحفظ.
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

    public Task<bool> IsActiveByIdAsync(Guid brandId, CancellationToken cancellationToken)
        => repository.Query()
            .AsNoTracking()
            .AnyAsync(x => x.Id == brandId && x.IsActive, cancellationToken);

    public void Add(Brand brand) => repository.Add(brand);
}
