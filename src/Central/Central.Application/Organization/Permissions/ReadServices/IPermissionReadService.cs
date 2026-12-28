using Central.Application.Organization.Permissions.DTOs;
using Central.Application.Organization.Permissions.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.Permissions.ReadServices;

/// <summary>Read-only permission queries.</summary>
public interface IPermissionReadService
{
    Task<Result<PagedResult<PermissionResponse>>> SearchAsync(PermissionFilter filter, CancellationToken cancellationToken);
}
