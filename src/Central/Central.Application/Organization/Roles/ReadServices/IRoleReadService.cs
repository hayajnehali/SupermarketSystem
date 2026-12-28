using Central.Application.Organization.Roles.DTOs;
using Central.Application.Organization.Roles.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.Roles.ReadServices;

/// <summary>Read-only role queries that project straight to response models.</summary>
public interface IRoleReadService
{
    Task<Result<PagedResult<RoleSummaryResponse>>> SearchAsync(RoleFilter filter, CancellationToken cancellationToken);
    Task<Result<RoleResponse>> GetAsync(Guid roleId, CancellationToken cancellationToken);
}
