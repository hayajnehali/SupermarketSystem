using Central.Application.Abstractions;
using Central.Application.Organization.Permissions.Repositories;
using Central.Application.Organization.Roles.Errors;
using Central.Application.Organization.Roles.Repositories;
using Central.Application.Organization.Roles.Requests;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Organization.Roles.Services;

/// <summary>
/// ينسّق تغيير صلاحيات الدور؛ يسري التغيير على حاملي الدور من أول طلب بعده.
/// </summary>
public sealed class RoleService(
    IRoleRepository roles,
    IPermissionRepository permissions,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    RequestValidator validator)
{
    public async Task<Result> SetPermissionsAsync(
        Guid roleId, RolePermissionsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;

        if (await roles.GetByIdAsync(roleId, cancellationToken) is not { } role)
            return Result.Failure(RoleErrors.NotFound(roleId));
        var permissionIds = request.PermissionIds.ToHashSet();
        if (!await permissions.AreActiveAsync(permissionIds, cancellationToken))
            return Result.Failure(RoleErrors.PermissionNotAvailable);

        var changed = ApplicationResults.RunDomainAction(RoleErrors.RuleViolation,
            () => role.SetPermissions(permissionIds, clock.UtcNow.UtcDateTime));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }
}
