using Central.Domain.ProductCatalog.Countries;

namespace Central.Application.ProductCatalog.Countries.Repositories;

/// <summary>Persistence contract for the Country aggregate root.</summary>
public interface ICountryRepository
{
    Task<Country?> GetByIdAsync(Guid countryId, CancellationToken cancellationToken);
    Task<bool> ExistsByCodeAsync(string countryCode, CancellationToken cancellationToken);
    void Add(Country country);
}
