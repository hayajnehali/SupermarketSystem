using Central.Domain.Organization.Permissions;

namespace Central.Application.Organization.Permissions.Repositories;

/// <summary>Persistence contract for the Permission aggregate root.</summary>
public interface IPermissionRepository
{
    Task<List<Permission>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>True when every one of these permissions exists and is active.</summary>
    Task<bool> AreActiveAsync(IReadOnlySet<Guid> permissionIds, CancellationToken cancellationToken);
    void Add(Permission permission);
}
