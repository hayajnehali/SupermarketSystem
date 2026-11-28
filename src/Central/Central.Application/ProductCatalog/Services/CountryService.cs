using Central.Application.Abstractions;
using Central.Application.ProductCatalog.Interfaces;
using Central.Application.ProductCatalog.Requests;
using Central.Domain.ProductCatalog;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Services;

/// <summary>
/// ينسّق حالات استخدام الدول؛ يتحقق من تفرّد رمز الدولة، ويحدّث الاسم أو حالة التفعيل عبر Aggregate ثم يحفظ باستخدام Unit of Work.
/// </summary>
public sealed class CountryService(ICountryRepository countries, ICentralUnitOfWork unitOfWork)
{
    public async Task<Guid> CreateAsync(CreateCountryRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var country = Country.Create(request.CountryCode, request.Name);
        if (await countries.ExistsByCodeAsync(country.CountryCode, cancellationToken))
            throw new InvalidOperationException($"Country code '{country.CountryCode}' is already in use.");
        countries.Add(country);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return country.Id;
    }

    public async Task UpdateNameAsync(Guid countryId, LocalizedString name, CancellationToken cancellationToken = default)
    {
        var country = await countries.GetByIdAsync(countryId, cancellationToken)
            ?? throw new InvalidOperationException($"Country '{countryId}' does not exist.");
        country.UpdateName(name);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(Guid countryId, CancellationToken cancellationToken = default)
    {
        var country = await countries.GetByIdAsync(countryId, cancellationToken)
            ?? throw new InvalidOperationException($"Country '{countryId}' does not exist.");
        country.Deactivate();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}