using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Central.Application.Pricing.PriceVersions.ReadServices;

/// <summary>The price lists that were published since a branch last asked. Every branch receives all of them.</summary>
public interface IPriceVersionChangeReadService
{
    Task<Result<ChangesResponse<PriceVersionContent>>> GetPublishedPriceVersionsAsync(
        Guid branchId, ChangesRequest request, CancellationToken cancellationToken);
}
