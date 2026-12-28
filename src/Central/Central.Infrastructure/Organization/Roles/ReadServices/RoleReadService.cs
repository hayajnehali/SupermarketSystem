using Central.Application.Organization.Permissions.DTOs;
using Central.Application.Organization.Roles.DTOs;
using Central.Application.Organization.Roles.Errors;
using Central.Application.Organization.Roles.Filters;
using Central.Application.Organization.Roles.ReadServices;
using Central.Domain.Organization.Permissions;
using Central.Domain.Organization.Roles;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.Roles.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة الأدوار وصلاحياتها بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class RoleReadService(
    IBaseRepository<Role> roles, IBaseRepository<Permission> permissions) : IRoleReadService
{
    public async Task<Result<PagedResult<RoleSummaryResponse>>> SearchAsync(RoleFilter filter, CancellationToken cancellationToken)
        => Result<PagedResult<RoleSummaryResponse>>.Success(await roles.Query().AsNoTracking()
            .OrderBy(x => x.RoleCode)
            .Select(x => new RoleSummaryResponse(x.Id, x.RoleCode, x.Name, x.IsActive, x.Permissions.Count))
            .ToPagedResultAsync(filter, cancellationToken));

    public async Task<Result<RoleResponse>> GetAsync(Guid roleId, CancellationToken cancellationToken)
    {
        var allPermissions = permissions.Query();
        var role = await roles.Query().AsNoTracking()
            .Where(x => x.Id == roleId)
            .Select(x => new RoleResponse(x.Id, x.RoleCode, x.Name, x.IsActive,
                allPermissions.Where(p => x.Permissions.Any(rp => rp.PermissionId == p.Id))
                    .OrderBy(p => p.PermissionCode)
                    .Select(p => new PermissionResponse(p.Id, p.PermissionCode, p.ModuleCode, p.IsActive))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
        return role is null
            ? Result<RoleResponse>.Failure(RoleErrors.NotFound(roleId))
            : Result<RoleResponse>.Success(role);
    }
}
