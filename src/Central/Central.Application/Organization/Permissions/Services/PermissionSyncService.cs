using Central.Application.Abstractions;
using Central.Application.Organization.InitialSetup.Errors;
using Central.Application.Organization.InitialSetup.Models;
using Central.Application.Organization.Permissions.Repositories;
using Central.Application.Organization.Roles.Repositories;
using Supermarket.Application.Shared.Results;
using Central.Domain.Organization.Permissions;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.Permissions.Services;

/// <summary>
/// يضيف الصلاحيات التي جاءت مع إصدار جديد ويمنحها لدور مدير المركز؛ يمكن تكراره ولا يغيّر أي دور آخر.
/// </summary>
public sealed class PermissionSyncService(
    IPermissionRepository permissions, IRoleRepository roles, ICentralUnitOfWork unitOfWork)
{
    /// <summary>The actor of these records: a deployment has no signed-in user.</summary>
    public static readonly Guid DeploymentActorId = new("de910000-0000-4000-8000-000000000001");

    /// <summary>Returns how many permissions were added.</summary>
    public async Task<Result<int>> SyncPermissionsAsync(
        IReadOnlyCollection<PermissionDefinition> definitions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        if (await roles.GetCentralAdminAsync(cancellationToken) is not { } centralAdmin)
            return Result<int>.Failure(InitialSetupErrors.NotDone);

        var stored = await permissions.GetAllAsync(cancellationToken);
        var codes = stored.Select(x => x.PermissionCode).ToHashSet(StringComparer.Ordinal);
        var added = definitions.Where(x => !codes.Contains(x.Code))
            .Select(x => Permission.Create(x.Code, x.Module, x.Resource, x.Action)).ToList();
        added.ForEach(permissions.Add);

        var granted = centralAdmin.Permissions.Select(x => x.PermissionId).ToHashSet();
        foreach (var permission in stored.Where(x => x.IsActive).Concat(added).Where(x => !granted.Contains(x.Id)))
            centralAdmin.GrantPermission(permission.Id);

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<int>.Success(added.Count) : Result<int>.Failure(commit.Errors);
    }
}
