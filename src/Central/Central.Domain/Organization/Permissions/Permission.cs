using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Organization.Permissions;

/// <summary>
/// جذر تجميع الصلاحية؛ يعرّف رمزاً مستقراً للمورد والإجراء، وتبقى إدارة منحها للأدوار ضمن تجميع Role.
/// </summary>
public sealed class Permission : AggregateRoot
{
    private Permission() { }
    public string PermissionCode { get; private set; } = string.Empty;
    public string ModuleCode { get; private set; } = string.Empty;
    public string ResourceCode { get; private set; } = string.Empty;
    public string ActionCode { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Permission Create(string permissionCode, string moduleCode, string resourceCode, string actionCode, string? description = null)
    {
        EnsureRequiredText(permissionCode, 120, nameof(permissionCode)); EnsureRequiredText(moduleCode, 60, nameof(moduleCode));
        EnsureRequiredText(resourceCode, 80, nameof(resourceCode)); EnsureRequiredText(actionCode, 60, nameof(actionCode));
        if (description?.Length > 500) throw new ArgumentOutOfRangeException(nameof(description));
        return new Permission { PermissionCode = permissionCode, ModuleCode = moduleCode, ResourceCode = resourceCode, ActionCode = actionCode, Description = description };
    }
    public void Deactivate()
    {
        if (!IsActive) throw new InvalidOperationException("Permission is already inactive.");
        IsActive = false;
    }
    private static void EnsureRequiredText(string value, int max, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > max) throw new ArgumentOutOfRangeException(name);
    }
}
