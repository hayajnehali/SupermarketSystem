using Central.Domain.Organization.Roles;

namespace Central.Application.Organization.Roles.Repositories;

/// <summary>Persistence contract for the Role aggregate root.</summary>
public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(Guid roleId, CancellationToken cancellationToken);
    Task<Role?> GetCentralAdminAsync(CancellationToken cancellationToken);
    void Add(Role role);
}
