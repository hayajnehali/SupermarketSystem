using Central.Domain.Organization.Permissions;

namespace Central.Application.Organization.Permissions.Repositories;

/// <summary>Persistence contract for the Permission aggregate root.</summary>
public interface IPermissionRepository
{
    void Add(Permission permission);
}
