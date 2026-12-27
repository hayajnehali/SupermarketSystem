using Supermarket.Domain.Shared.Entities;

namespace Central.Infrastructure.Identity;

/// <summary>
/// عضوية حساب الموظف في دور من أدوار النظام (TD-29)؛ سجل مستقل يربط الحساب بالدور ولا يملكه أي منهما.
/// </summary>
public sealed class UserRole : AggregateRoot
{
    private UserRole() { }

    public UserRole(Guid userId, Guid roleId)
    {
        UserId = userId;
        RoleId = roleId;
    }

    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
}
