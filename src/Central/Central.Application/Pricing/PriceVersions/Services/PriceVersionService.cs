using Central.Application.Abstractions;
using Central.Application.Pricing.PriceVersions.Errors;
using Central.Application.Pricing.PriceVersions.Repositories;
using Central.Application.Pricing.PriceVersions.Requests;
using Central.Domain.Pricing.PriceVersions;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Pricing.PriceVersions.Services;

/// <summary>
/// ينسّق إنشاء قائمة الأسعار وتعديلها واعتمادها ونشرها؛ تصل المنشورة إلى الفروع مع المزامنة التالية (TD-64).
/// </summary>
public sealed class PriceVersionService(
    IPriceVersionRepository versions, ICentralUnitOfWork unitOfWork, IClock clock, ICurrentActor actor, RequestValidator validator)
{
    public async Task<Result<Guid>> CreateAsync(PriceVersionRequest request, CancellationToken cancellationToken = default)
    {
        var items = await ValidateAndBuildPricesAsync(request, cancellationToken);
        if (!items.IsSuccess)
            return Result<Guid>.Failure(items.Errors);

        var created = ApplicationResults.RunDomainAction(PriceVersionErrors.RuleViolation,
            () => PriceVersion.Create(request.EffectiveFromUtc, request.EffectiveToUtc, items.Data));
        if (!created.IsSuccess)
            return Result<Guid>.Failure(created.Errors);

        versions.Add(created.Data);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(created.Data.Id) : Result<Guid>.Failure(commit.Errors);
    }

    public async Task<Result> UpdateAsync(
        Guid priceVersionId, PriceVersionRequest request, CancellationToken cancellationToken = default)
    {
        var items = await ValidateAndBuildPricesAsync(request, cancellationToken);
        if (!items.IsSuccess)
            return items;
        return await ChangeAndSaveAsync(
            priceVersionId, await versions.GetWithPricesAsync(priceVersionId, cancellationToken),
            version => version.UpdateDraft(request.EffectiveFromUtc, request.EffectiveToUtc, items.Data, clock.UtcNow.UtcDateTime),
            cancellationToken);
    }

    /// <summary>A draft can wait for days, so its products are checked again.</summary>
    public async Task<Result> ApproveAsync(Guid priceVersionId, CancellationToken cancellationToken = default)
    {
        if (await versions.GetWithPricesAsync(priceVersionId, cancellationToken) is not { } version)
            return Result.Failure(PriceVersionErrors.NotFound(priceVersionId));

        var approved = ApplicationResults.RunDomainAction(PriceVersionErrors.RuleViolation,
            () => version.Approve(actor.RequireUserId(), clock.UtcNow.UtcDateTime));
        if (!approved.IsSuccess)
            return approved;
        var sellable = await versions.GetSellableUnitsAsync([.. version.Prices.Select(x => x.ProductUnitId)], cancellationToken);
        return sellable.Count == version.Prices.Count
            ? await unitOfWork.CommitAsync(cancellationToken)
            : Result.Failure(PriceVersionErrors.PriceNotAvailable);
    }

    /// <summary>Two parallel publications take the same number, and the second save fails with a conflict.</summary>
    public async Task<Result> PublishAsync(Guid priceVersionId, CancellationToken cancellationToken = default)
    {
        var versionNumber = await versions.GetLastVersionNumberAsync(cancellationToken) + 1;
        return await ChangeAndSaveAsync(
            priceVersionId, await versions.GetByIdAsync(priceVersionId, cancellationToken),
            version => version.Publish(versionNumber, actor.RequireUserId(), clock.UtcNow.UtcDateTime), cancellationToken);
    }

    private async Task<Result> ChangeAndSaveAsync(
        Guid priceVersionId, PriceVersion? version, Action<PriceVersion> change, CancellationToken cancellationToken)
    {
        if (version is null)
            return Result.Failure(PriceVersionErrors.NotFound(priceVersionId));

        var changed = ApplicationResults.RunDomainAction(PriceVersionErrors.RuleViolation, () => change(version));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    private async Task<Result<IReadOnlyCollection<ProductPriceItem>>> ValidateAndBuildPricesAsync(
        PriceVersionRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<IReadOnlyCollection<ProductPriceItem>>.Failure(validation.Errors);

        var sellable = await versions.GetSellableUnitsAsync([.. request.Prices.Select(x => x.ProductUnitId).Distinct()], cancellationToken);
        var errors = request.Prices
            .Select((price, index) => sellable.TryGetValue(price.ProductUnitId, out var productId) && productId == price.ProductId
                ? null : PriceVersionErrors.UnitNotSellable(index))
            .OfType<Error>().ToArray();
        return errors.Length == 0
            ? Result<IReadOnlyCollection<ProductPriceItem>>.Success(
                [.. request.Prices.Select(x => new ProductPriceItem(x.ProductId, x.ProductUnitId, x.UnitPrice))])
            : Result<IReadOnlyCollection<ProductPriceItem>>.Failure(errors);
    }
}
