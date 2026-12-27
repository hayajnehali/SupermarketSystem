using Central.Domain.Organization.Roles;

namespace Central.Application.Organization.Roles.Repositories;

/// <summary>Persistence contract for the Role aggregate root.</summary>
public interface IRoleRepository
{
    void Add(Role role);
}
