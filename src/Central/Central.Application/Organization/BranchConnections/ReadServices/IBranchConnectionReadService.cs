using Central.Application.Organization.BranchConnections.DTOs;
using Central.Application.Organization.BranchConnections.Filters;
using Central.Application.Organization.BranchConnections.Models;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.BranchConnections.ReadServices;

/// <summary>Read-only branch connection queries, including the check that authenticates every branch request.</summary>
public interface IBranchConnectionReadService
{
    Task<Result<PagedResult<BranchConnectionSummaryResponse>>> SearchAsync(
        BranchConnectionFilter filter, CancellationToken cancellationToken);
    Task<Result<BranchConnectionResponse>> GetAsync(Guid branchId, CancellationToken cancellationToken);

    /// <summary>Null when the key is unknown or revoked, or its branch is suspended.</summary>
    Task<VerifiedBranchKey?> VerifyKeyAsync(string keyHash, CancellationToken cancellationToken);
}
