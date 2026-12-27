using Central.Domain.ProductCatalog.Brands;

namespace Central.Application.ProductCatalog.Brands.Repositories;

/// <summary>Persistence contract for the Brand aggregate root.</summary>
public interface IBrandRepository
{
    Task<Brand?> GetByIdAsync(Guid brandId, CancellationToken cancellationToken);
    Task<bool> ExistsByCodeAsync(string brandCode, CancellationToken cancellationToken);
    void Add(Brand brand);
}
