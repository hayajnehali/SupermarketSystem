using Central.Application.Abstractions;
using Central.Application.ProductCatalog.Countries.Errors;
using Central.Application.ProductCatalog.Countries.Repositories;
using Central.Application.ProductCatalog.Countries.Requests;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.ProductCatalog.Countries;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Countries.Services;

/// <summary>
/// ينسّق حالات استخدام الدول؛ يتحقق من تفرّد رمز الدولة، ويحدّث الاسم أو حالة التفعيل عبر Aggregate ثم يحفظ باستخدام Unit of Work.
/// </summary>
public sealed class CountryService(
    ICountryRepository countries,
    ICentralUnitOfWork unitOfWork,
    RequestValidator validator)
{
    public async Task<Result<Guid>> CreateAsync(CreateCountryRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);

        var created = ApplicationResults.RunDomainAction(CountryErrors.RuleViolation,
            () => Country.Create(request.CountryCode, request.Name));
        if (!created.IsSuccess)
            return Result<Guid>.Failure(created.Errors);

        var country = created.Data;
        if (await countries.ExistsByCodeAsync(country.CountryCode, cancellationToken))
            return Result<Guid>.Failure(CountryErrors.CodeInUse(country.CountryCode));

        countries.Add(country);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(country.Id) : Result<Guid>.Failure(commit.Errors);
    }

    public async Task<Result> UpdateAsync(
        Guid countryId, UpdateCountryRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await LoadChangeAndSaveAsync(countryId, country => country.UpdateName(request.Name), cancellationToken)
            : validation;
    }

    public Task<Result> DeactivateAsync(Guid countryId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(countryId, country => country.Deactivate(), cancellationToken);

    private async Task<Result> LoadChangeAndSaveAsync(Guid countryId, Action<Country> change, CancellationToken cancellationToken)
    {
        if (await countries.GetByIdAsync(countryId, cancellationToken) is not { } country)
            return Result.Failure(CountryErrors.NotFound(countryId));

        var changed = ApplicationResults.RunDomainAction(CountryErrors.RuleViolation, () => change(country));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }
}
