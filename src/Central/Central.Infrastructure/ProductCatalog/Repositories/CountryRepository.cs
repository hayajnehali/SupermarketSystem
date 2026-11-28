using Central.Application.ProductCatalog.Interfaces;
using Central.Domain.ProductCatalog;
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Central.Infrastructure.ProductCatalog.Repositories;

/// <summary>EF Core query implementation for the Country aggregate.</summary>
/// <summary>
/// ينفذ استعلامات الوصول إلى Aggregate الدولة باستخدام BaseRepository دون امتلاك DbContext أو تنفيذ الحفظ.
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

    public Task<bool> IsActiveByIdAsync(Guid countryId, CancellationToken cancellationToken)
        => repository.Query()
            .AsNoTracking()
            .AnyAsync(x => x.Id == countryId && x.IsActive, cancellationToken);

    public void Add(Country country) => repository.Add(country);
}
