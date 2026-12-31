using Central.Domain.Pricing.PriceVersions;

namespace Central.Application.Pricing.PriceVersions.Repositories;

/// <summary>Persistence contract for the PriceVersion aggregate root.</summary>
public interface IPriceVersionRepository
{
    /// <summary>Loads the tracked price list without its prices, for a change that does not read them.</summary>
    Task<PriceVersion?> GetByIdAsync(Guid priceVersionId, CancellationToken cancellationToken);

    /// <summary>Loads the tracked price list with its prices.</summary>
    Task<PriceVersion?> GetWithPricesAsync(Guid priceVersionId, CancellationToken cancellationToken);

    /// <summary>
    /// The units among these that can be sold, with their product. The unit is active and for sale, and its product is not
    /// deactivated. A draft product is accepted, so that it can have a price before it is activated.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, Guid>> GetSellableUnitsAsync(
        IReadOnlyCollection<Guid> productUnitIds, CancellationToken cancellationToken);

    /// <summary>Zero before the first publication.</summary>
    Task<int> GetLastVersionNumberAsync(CancellationToken cancellationToken);
    void Add(PriceVersion version);
}
