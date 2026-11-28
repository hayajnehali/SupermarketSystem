using Central.Domain.ProductCatalog;

namespace Central.Application.ProductCatalog.Interfaces;

/// <summary>Persistence contract for the Country aggregate root.</summary>
public interface ICountryRepository
{
    Task<Country?> GetByIdAsync(Guid countryId, CancellationToken cancellationToken);
    Task<bool> ExistsByCodeAsync(string countryCode, CancellationToken cancellationToken);
    Task<bool> IsActiveByIdAsync(Guid countryId, CancellationToken cancellationToken);
    void Add(Country country);
}
