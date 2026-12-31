using Branch.Domain.Pricing.BranchPriceVersions;

namespace Branch.Application.Pricing.BranchPriceVersions.Repositories;

/// <summary>Persistence contract for the BranchPriceVersion aggregate root.</summary>
public interface IBranchPriceVersionRepository
{
    /// <summary>The known price lists among these Central identities, without their prices, because a published list never changes.</summary>
    Task<IReadOnlyDictionary<Guid, BranchPriceVersion>> GetByPriceVersionIdsAsync(
        IReadOnlyCollection<Guid> priceVersionIds, CancellationToken cancellationToken);
    void Add(BranchPriceVersion version);
}
