using Central.Application.Abstractions;
using Central.Application.Procurement.Suppliers.Errors;
using Central.Application.Procurement.Suppliers.Repositories;
using Central.Application.Procurement.Suppliers.Requests;
using Central.Application.ProductCatalog.Products.Repositories;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Procurement.Suppliers;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Procurement.Suppliers.Services;

/// <summary>
/// ينسّق أسعار شراء منتجات المورد ورموزها لديه؛ يحمّل من المورد ما يخص المنتج المطلوب فقط.
/// </summary>
public sealed class SupplierProductService(
    ISupplierRepository suppliers,
    IProductRepository products,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    RequestValidator validator)
{
    public async Task<Result> AddPriceAsync(
        Guid supplierId, Guid productId, SupplierProductPriceRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (!await products.ExistsWithUnitAsync(productId, request.ProductUnitId, cancellationToken))
            return Result.Failure(SupplierErrors.ProductNotFound);

        return await ChangePricesAndSaveAsync(supplierId, productId, supplier => supplier.AddProductPrice(
            productId, request.ProductUnitId, request.UnitPurchasePrice, request.EffectiveFromUtc,
            request.EffectiveToUtc, clock.UtcNow.UtcDateTime), cancellationToken);
    }

    public async Task<Result> EndPriceAsync(
        Guid supplierId, Guid productId, Guid priceId, EndSupplierProductPriceRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await ChangePricesAndSaveAsync(supplierId, productId, supplier => supplier.EndProductPrice(
                priceId, request.EffectiveToUtc, clock.UtcNow.UtcDateTime), cancellationToken)
            : validation;
    }

    public Task<Result> DeactivatePriceAsync(
        Guid supplierId, Guid productId, Guid priceId, CancellationToken cancellationToken = default)
        => ChangePricesAndSaveAsync(supplierId, productId,
            supplier => supplier.DeactivateProductPrice(priceId, clock.UtcNow.UtcDateTime), cancellationToken);

    public async Task<Result> AddIdentifierAsync(
        Guid supplierId, Guid productId, SupplierProductIdentifierRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        var checks = await suppliers.CheckNewIdentifierAsync(
            supplierId, productId, request.ProductUnitId, request.SupplierProductCode, request.SupplierBarcode, cancellationToken);
        if (checks is null)
            return Result.Failure(SupplierErrors.ProductNotFound);
        if (request.SupplierProductCode is { } code && checks.CodeIsUsed)
            return Result.Failure(SupplierErrors.ProductCodeInUse(code));
        if (request.SupplierBarcode is { } barcode && checks.BarcodeIsUsed)
            return Result.Failure(SupplierErrors.ProductBarcodeInUse(barcode));

        return await ChangeIdentifiersAndSaveAsync(supplierId, productId, supplier => supplier.AddProductIdentifier(
            productId, request.ProductUnitId, request.SupplierProductCode, request.SupplierBarcode), cancellationToken);
    }

    public Task<Result> DeactivateIdentifierAsync(
        Guid supplierId, Guid productId, Guid identifierId, CancellationToken cancellationToken = default)
        => ChangeIdentifiersAndSaveAsync(supplierId, productId, supplier => supplier.DeactivateProductIdentifier(identifierId), cancellationToken);

    private async Task<Result> ChangePricesAndSaveAsync(
        Guid supplierId, Guid productId, Action<Supplier> change, CancellationToken cancellationToken)
        => await ChangeAndSaveAsync(
            supplierId, await suppliers.GetWithPricesAsync(supplierId, productId, cancellationToken), change, cancellationToken);

    private async Task<Result> ChangeIdentifiersAndSaveAsync(
        Guid supplierId, Guid productId, Action<Supplier> change, CancellationToken cancellationToken)
        => await ChangeAndSaveAsync(
            supplierId, await suppliers.GetWithIdentifiersAsync(supplierId, productId, cancellationToken), change, cancellationToken);

    private async Task<Result> ChangeAndSaveAsync(
        Guid supplierId, Supplier? supplier, Action<Supplier> change, CancellationToken cancellationToken)
    {
        if (supplier is null)
            return Result.Failure(SupplierErrors.NotFound(supplierId));

        var changed = ApplicationResults.RunDomainAction(SupplierErrors.RuleViolation, () => change(supplier));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }
}
