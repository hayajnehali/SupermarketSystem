using Central.Domain.Organization;
using Xunit;

namespace Central.Domain.UnitTests.Organization;

/// <summary>
/// اختبارات حماية الأدوار النظامية ومنع تكرار منح الصلاحيات.
/// </summary>
public sealed class RoleTests
{
    [Fact]
    public void SystemRole_CannotBeDeactivated_AndDuplicateGrantsAreRejected()
    {
        var role = Role.Create("ADMIN", "Administrator", "ADMINISTRATOR", Guid.NewGuid().ToString("N"), true);
        var permissionId = Guid.NewGuid();
        role.GrantPermission(permissionId);
        Assert.Throws<InvalidOperationException>(() => role.GrantPermission(permissionId));
        Assert.Throws<InvalidOperationException>(role.Deactivate);
        role.RevokePermission(permissionId);
        Assert.Empty(role.PermissionIds);
    }
}
