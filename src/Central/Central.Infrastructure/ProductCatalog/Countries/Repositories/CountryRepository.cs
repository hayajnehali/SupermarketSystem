using Central.Application.ProductCatalog.Countries.Repositories;
using Central.Domain.ProductCatalog.Countries;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.ProductCatalog.Countries.Repositories;

/// <summary>
/// ينفّذ استعلامات EF Core الخاصة بـ Country Aggregate من خلال المستودع العام، دون الاعتماد مباشرة على سياق قاعدة البيانات أو تنفيذ عملية الحفظ.
/// </summary>
public sealed class CountryRepository(
    IBaseRepository<Country> repository) : ICountryRepository
{
    public Task<Country?> GetByIdAsync(Guid countryId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(countryId, cancellationToken);

    public Task<bool> ExistsByCodeAsync(string countryCode, CancellationToken cancellationToken)
        => repository.Query()
            .AsNoTracking()
            .AnyAsync(x => x.CountryCode == countryCode, cancellationToken);

    public void Add(Country country) => repository.Add(country);
}
