using Central.Application.Organization.Branches.DTOs;
using Central.Application.Organization.Branches.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.Branches.ReadServices;

/// <summary>Read-only branch queries that project straight to response models.</summary>
public interface IBranchReadService
{
    Task<Result<PagedResult<BranchResponse>>> SearchAsync(BranchFilter filter, CancellationToken cancellationToken);
    Task<Result<BranchResponse>> GetAsync(Guid branchId, CancellationToken cancellationToken);
}
