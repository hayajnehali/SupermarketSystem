using Central.Application.Organization.Permissions.DTOs;
using Central.Application.Organization.Permissions.Filters;
using Central.Application.Organization.Permissions.ReadServices;
using Central.Domain.Organization.Permissions;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.Permissions.ReadServices;

/// <summary>
/// ينفّذ البحث في الصلاحيات بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class PermissionReadService(IBaseRepository<Permission> permissions) : IPermissionReadService
{
    public async Task<Result<PagedResult<PermissionResponse>>> SearchAsync(PermissionFilter filter, CancellationToken cancellationToken)
    {
        var query = permissions.Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.ModuleCode))
            query = query.Where(x => x.ModuleCode == filter.ModuleCode);
        if (filter.IsActive is { } isActive)
            query = query.Where(x => x.IsActive == isActive);

        var page = await query.OrderBy(x => x.PermissionCode)
            .Select(x => new PermissionResponse(x.Id, x.PermissionCode, x.ModuleCode, x.IsActive))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<PermissionResponse>>.Success(page);
    }
}
