using Supermarket.Domain.Shared.ValueObjects;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يترجم قاعدة السعر الساري في PublishedPrice إلى استعلام؛ يستخدمه المركز والفرع.
/// </summary>
public static class PublishedPriceQueries
{
    /// <summary>The effective prices, the one that applies first. Filter by unit and take the first.</summary>
    public static IQueryable<PublishedPrice> EffectiveAt(this IQueryable<PublishedPrice> prices, DateTime atUtc)
        => prices.Where(PublishedPrice.IsEffectiveAt(atUtc))
            .OrderByDescending(x => x.EffectiveFromUtc).ThenByDescending(x => x.VersionNumber);
}
