using Branch.Domain.Pricing.BranchPriceVersions;
using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Infrastructure.Pricing.BranchPriceVersions.Persistence;

/// <summary>
/// يعرض أسعار الفرع بالشكل المشترك الذي تطبَّق عليه قاعدة السعر الساري.
/// </summary>
internal static class PublishedPriceSource
{
    public static IQueryable<PublishedPrice> SelectPublishedPrices(this IQueryable<BranchPriceVersion> versions)
        => versions.SelectMany(x => x.Prices, (x, price) => new PublishedPrice
        {
            ProductId = price.ProductId, ProductUnitId = price.ProductUnitId, UnitPrice = price.UnitPrice,
            VersionNumber = x.VersionNumber, EffectiveFromUtc = x.EffectiveFromUtc, EffectiveToUtc = x.EffectiveToUtc
        });
}
