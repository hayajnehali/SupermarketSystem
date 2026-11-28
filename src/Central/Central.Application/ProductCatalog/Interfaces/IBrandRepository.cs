using Central.Domain.ProductCatalog;

namespace Central.Application.ProductCatalog.Interfaces;

/// <summary>Persistence contract for the Brand aggregate root.</summary>
public interface IBrandRepository
{
    Task<bool> ExistsByCodeAsync(string brandCode, CancellationToken cancellationToken);
    Task<bool> IsActiveByIdAsync(Guid brandId, CancellationToken cancellationToken);
    void Add(Brand brand);
}
