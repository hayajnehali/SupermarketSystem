using Central.Application.Abstractions;
using Central.Application.ProductCatalog.Brands.Errors;
using Central.Application.ProductCatalog.Brands.Repositories;
using Central.Application.ProductCatalog.Brands.Requests;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.ProductCatalog.Brands;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Brands.Services;

/// <summary>
/// ينسّق حالات استخدام العلامات التجارية؛ يتحقق من تفرّد الرمز، ويستدعي سلوك Aggregate ثم يحفظ التغييرات عبر Unit of Work.
/// </summary>
public sealed class BrandService(
    IBrandRepository brands,
    ICentralUnitOfWork unitOfWork,
    RequestValidator validator)
{
    public async Task<Result<Guid>> CreateAsync(CreateBrandRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);

        var created = ApplicationResults.RunDomainAction(BrandErrors.RuleViolation,
            () => Brand.Create(request.BrandCode, request.Name, request.Description));
        if (!created.IsSuccess)
            return Result<Guid>.Failure(created.Errors);

        var brand = created.Data;
        if (await brands.ExistsByCodeAsync(brand.BrandCode, cancellationToken))
            return Result<Guid>.Failure(BrandErrors.CodeInUse(brand.BrandCode));

        brands.Add(brand);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(brand.Id) : Result<Guid>.Failure(commit.Errors);
    }

    public async Task<Result> UpdateAsync(
        Guid brandId, UpdateBrandRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await LoadChangeAndSaveAsync(brandId, brand =>
            {
                brand.UpdateName(request.Name);
                brand.UpdateDescription(request.Description);
            }, cancellationToken)
            : validation;
    }

    public Task<Result> DeactivateAsync(Guid brandId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(brandId, brand => brand.Deactivate(), cancellationToken);

    private async Task<Result> LoadChangeAndSaveAsync(Guid brandId, Action<Brand> change, CancellationToken cancellationToken)
    {
        if (await brands.GetByIdAsync(brandId, cancellationToken) is not { } brand)
            return Result.Failure(BrandErrors.NotFound(brandId));

        var changed = ApplicationResults.RunDomainAction(BrandErrors.RuleViolation, () => change(brand));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }
}
