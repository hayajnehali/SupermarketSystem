using Central.Domain.Pricing.PriceVersions;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Infrastructure.Pricing.PriceVersions.Persistence;

/// <summary>
/// يعرض أسعار القوائم المنشورة بالشكل المشترك الذي تطبَّق عليه قاعدة السعر الساري.
/// </summary>
internal static class PublishedPriceSource
{
    public static IQueryable<PublishedPrice> SelectPublishedPrices(this IQueryable<PriceVersion> versions)
        => versions.Where(x => x.Status == PriceVersionStatus.Published)
            .SelectMany(x => x.Prices, (x, price) => new PublishedPrice
            {
                ProductId = price.ProductId, ProductUnitId = price.ProductUnitId, UnitPrice = price.UnitPrice,
                VersionNumber = x.VersionNumber!.Value, EffectiveFromUtc = x.EffectiveFromUtc, EffectiveToUtc = x.EffectiveToUtc
            });
}
