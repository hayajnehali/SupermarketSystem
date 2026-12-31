using Central.Application.Abstractions;
using Central.Application.ProductCatalog.ProductCategories.Repositories;
using Central.Application.ProductCatalog.Products.Errors;
using Central.Application.ProductCatalog.Products.Models;
using Central.Application.ProductCatalog.Products.Repositories;
using Central.Application.ProductCatalog.Products.Requests;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.ProductCatalog.Products;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.ProductCatalog.Products.Services;

/// <summary>
/// ينسّق حالات استخدام المنتج ووحداته وباركوداته وتحويلاته ومكوناته؛ يتحقق من المراجع المرتبطة، ويضيف وحداته ويفعّله عند الطلب، ثم يحفظ Aggregate مرة واحدة عبر Unit of Work.
/// </summary>
public sealed class ProductService(
    IProductRepository products,
    IProductCategoryRepository categories,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    RequestValidator validator)
{
    public async Task<Result<Guid>> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);
        ArgumentNullException.ThrowIfNull(request.Units);

        var checks = await products.CheckNewProductAsync(
            request.Sku, request.CategoryId, request.BrandId, request.CountryOfOriginId, cancellationToken);
        if (checks is null)
            return Result<Guid>.Failure(ProductErrors.CategoryNotAvailable(request.CategoryId));
        if (request.BrandId is { } brandId && !checks.BrandIsAvailable)
            return Result<Guid>.Failure(ProductErrors.BrandNotAvailable(brandId));
        if (request.CountryOfOriginId is { } countryId && !checks.CountryIsAvailable)
            return Result<Guid>.Failure(ProductErrors.CountryNotAvailable(countryId));

        var created = ApplicationResults.RunDomainAction(ProductErrors.RuleViolation, () => CreateProductWithUnits(request));
        if (!created.IsSuccess)
            return Result<Guid>.Failure(created.Errors);

        var product = created.Data;
        if (checks.SkuExists)
            return Result<Guid>.Failure(ProductErrors.SkuInUse(product.Sku));

        products.Add(product);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(product.Id) : Result<Guid>.Failure(commit.Errors);
    }

    public async Task<Result> UpdateAsync(
        Guid productId, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;

        if (await products.GetByIdAsync(productId, ProductParts.None, cancellationToken) is not { } product)
            return Result.Failure(ProductErrors.NotFound(productId));
        if (request.CategoryId != product.CategoryId
            && !await categories.IsActiveByIdAsync(request.CategoryId, cancellationToken))
        {
            return Result.Failure(ProductErrors.CategoryNotAvailable(request.CategoryId));
        }

        var changed = ApplicationResults.RunDomainAction(ProductErrors.RuleViolation,
            () => product.UpdateDetails(request.Name, request.Description, request.CategoryId));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    public Task<Result> ActivateAsync(Guid productId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(productId, ProductParts.Units, product => product.Activate(), cancellationToken);

    public Task<Result> DeactivateAsync(Guid productId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(productId, ProductParts.None, product => product.Deactivate(), cancellationToken);

    public async Task<Result> AddUnitAsync(
        Guid productId, ProductUnitRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await LoadChangeAndSaveAsync(productId, ProductParts.Units, product => AddUnitToProduct(product, request), cancellationToken)
            : validation;
    }

    public Task<Result> DeactivateUnitAsync(Guid productId, Guid unitId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(productId, ProductParts.Units, product => product.DeactivateUnit(unitId), cancellationToken);

    public async Task<Result> AddBarcodeAsync(
        Guid productId, ProductBarcodeRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;

        if (await products.GetByIdAsync(productId, ProductParts.Units | ProductParts.Barcodes, cancellationToken) is not { } product)
            return Result.Failure(ProductErrors.NotFound(productId));

        var changed = ApplicationResults.RunDomainAction(ProductErrors.RuleViolation,
            () => product.AddBarcode(request.Value, request.Type, request.ProductUnitId, request.IsPrimary));
        if (!changed.IsSuccess)
            return changed;
        if (await products.FindSkuByActiveBarcodeAsync(request.Value.Trim(), cancellationToken) is { } ownerSku)
            return Result.Failure(ProductErrors.BarcodeInUse(ownerSku));

        return await unitOfWork.CommitAsync(cancellationToken);
    }

    public Task<Result> DeactivateBarcodeAsync(Guid productId, Guid barcodeId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(productId, ProductParts.Barcodes, product => product.DeactivateBarcode(barcodeId, clock.UtcNow.UtcDateTime), cancellationToken);

    public async Task<Result> AddUnitConversionAsync(
        Guid productId, ProductUnitConversionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await LoadChangeAndSaveAsync(productId, ProductParts.Units | ProductParts.UnitConversions, product => product.AddUnitConversion(
                request.FromProductUnitId,
                request.ToProductUnitId,
                request.ConversionFactor,
                request.EffectiveFromUtc,
                request.EffectiveToUtc), cancellationToken)
            : validation;
    }

    public async Task<Result> EndUnitConversionAsync(
        Guid productId, Guid conversionId, EndEffectivePeriodRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await LoadChangeAndSaveAsync(
                productId, ProductParts.UnitConversions, product => product.EndUnitConversion(conversionId, request.EffectiveToUtc), cancellationToken)
            : validation;
    }

    public async Task<Result> AddComponentAsync(
        Guid productId, ProductComponentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;

        if (await products.GetByIdAsync(productId, ProductParts.Components, cancellationToken) is not { } product)
            return Result.Failure(ProductErrors.NotFound(productId));
        if (!await products.IsActiveWithUnitAsync(
            request.ComponentProductId, request.ComponentProductUnitId, cancellationToken))
        {
            return Result.Failure(ProductErrors.ComponentNotAvailable);
        }

        var changed = ApplicationResults.RunDomainAction(ProductErrors.RuleViolation, () => product.AddCompositeComponent(
            request.ComponentProductId,
            request.ComponentProductUnitId,
            request.ComponentQuantity,
            request.EffectiveFromUtc,
            request.EffectiveToUtc));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    public async Task<Result> EndComponentAsync(
        Guid productId, Guid componentId, EndEffectivePeriodRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await LoadChangeAndSaveAsync(
                productId, ProductParts.Components, product => product.EndCompositeComponent(componentId, request.EffectiveToUtc), cancellationToken)
            : validation;
    }

    private async Task<Result> LoadChangeAndSaveAsync(
        Guid productId, ProductParts parts, Action<Product> change, CancellationToken cancellationToken)
    {
        if (await products.GetByIdAsync(productId, parts, cancellationToken) is not { } product)
            return Result.Failure(ProductErrors.NotFound(productId));

        var changed = ApplicationResults.RunDomainAction(ProductErrors.RuleViolation, () => change(product));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    private static Product CreateProductWithUnits(CreateProductRequest request)
    {
        var product = Product.Create(
            request.Sku,
            request.Name,
            request.CategoryId,
            request.BrandId,
            request.CountryOfOriginId,
            request.RequiresExpiryTracking,
            request.Description);
        foreach (var unit in request.Units)
            AddUnitToProduct(product, unit);
        if (request.Activate)
            product.Activate();
        return product;
    }

    private static void AddUnitToProduct(Product product, ProductUnitRequest unit)
        => product.AddUnit(
            unit.Code,
            unit.Name,
            unit.Kind,
            unit.IsInventoryBaseUnit,
            unit.IsSellable,
            unit.IsOpenPackAllowed,
            unit.IsWeightBased,
            unit.QuantityPrecision);
}
