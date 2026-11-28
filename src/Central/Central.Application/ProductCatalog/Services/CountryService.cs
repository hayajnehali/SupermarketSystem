using Central.Application.Abstractions;
using Central.Application.ProductCatalog.Interfaces;
using Central.Application.ProductCatalog.Requests;
using Central.Domain.ProductCatalog;

namespace Central.Application.ProductCatalog.Services;

/// <summary>Application service coordinating Country validation and persistence.</summary>
public sealed class CountryService(
    ICountryRepository countries,
    ICentralUnitOfWork unitOfWork)
{
    public async Task<Guid> CreateAsync(
        CreateCountryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var country = Country.Create(request.CountryCode, request.Name);
        if (await countries.ExistsByCodeAsync(country.CountryCode, cancellationToken))
            throw new InvalidOperationException($"Country code '{country.CountryCode}' is already in use.");

        countries.Add(country);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return country.Id;
    }
}
