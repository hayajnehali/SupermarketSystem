using Central.Application.Pricing.PriceVersions.ReadServices;
using Central.Domain.Pricing.PriceVersions;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchReferenceData;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Pricing.PriceVersions.ReadServices;

/// <summary>
/// يقرأ قوائم الأسعار التي نُشرت بعد رقم معروف، لإرسالها إلى الفروع.
/// </summary>
public sealed class PriceVersionChangeReadService(IBaseRepository<PriceVersion> versions) : IPriceVersionChangeReadService
{
    public async Task<Result<ChangesResponse<PriceVersionContent>>> GetPublishedPriceVersionsAsync(
        Guid branchId, ChangesRequest request, CancellationToken cancellationToken)
    {
        // Publishing changes the row of the list itself, and nothing changes after it.
        var published = versions.Query().AsNoTracking().Where(x => x.Status == PriceVersionStatus.Published);
        var changes = published.Select(x => new ChangedRow { AggregateId = x.Id, Sequence = RowVersions.ToNumber(x.RowVersion) });
        var page = await ChangeFeed.ReadChangedPageAsync(published, changes, request.KnownSequence, cancellationToken);

        var items = page.AggregateIds.Count == 0 ? [] : await published
            .Where(x => page.AggregateIds.Contains(x.Id))
            .OrderBy(x => x.VersionNumber)
            .Select(x => new PriceVersionContent(
                x.Id, x.VersionNumber!.Value, x.CurrencyCode, x.EffectiveFromUtc, x.EffectiveToUtc,
                x.Prices.Select(p => new ProductPriceContent(p.ProductId, p.ProductUnitId, p.UnitPrice)).ToList()))
            .ToListAsync(cancellationToken);
        return Result<ChangesResponse<PriceVersionContent>>.Success(new(branchId, page.Sequence, page.HasMore, items));
    }
}
