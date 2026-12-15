using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Organization;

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
        Required(permissionCode, 120, nameof(permissionCode)); Required(moduleCode, 60, nameof(moduleCode));
        Required(resourceCode, 80, nameof(resourceCode)); Required(actionCode, 60, nameof(actionCode));
        if (description?.Length > 500) throw new ArgumentOutOfRangeException(nameof(description));
        return new Permission { PermissionCode = permissionCode, ModuleCode = moduleCode, ResourceCode = resourceCode, ActionCode = actionCode, Description = description };
    }
    public void Deactivate()
    {
        if (!IsActive) throw new InvalidOperationException("Permission is already inactive.");
        IsActive = false;
    }
    private static void Required(string value, int max, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > max) throw new ArgumentOutOfRangeException(name);
    }
}

/// <summary>
/// جذر تجميع الدور المرتبط بمخزن Identity؛ يدير صلاحياته بالمعرّفات ويحمي الأدوار النظامية من التعطيل العرضي.
/// </summary>
public sealed class Role : AggregateRoot
{
    private readonly HashSet<Guid> _permissionIds = [];
    private Role() { }
    public string RoleCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public string ConcurrencyStamp { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsSystemRole { get; private set; }
    public bool IsActive { get; private set; } = true;
    public IReadOnlyCollection<Guid> PermissionIds => _permissionIds.ToArray();

    public static Role Create(string roleCode, string name, string normalizedName, string concurrencyStamp, bool isSystemRole, string? description = null)
    {
        Required(roleCode, 50, nameof(roleCode)); Required(name, 120, nameof(name)); Required(normalizedName, 256, nameof(normalizedName));
        Required(concurrencyStamp, 64, nameof(concurrencyStamp)); if (description?.Length > 500) throw new ArgumentOutOfRangeException(nameof(description));
        return new Role { RoleCode = roleCode, Name = name, NormalizedName = normalizedName, ConcurrencyStamp = concurrencyStamp,
            IsSystemRole = isSystemRole, Description = description };
    }
    public void Rename(string name, string normalizedName, string concurrencyStamp)
    {
        EnsureActive(); Required(name, 120, nameof(name)); Required(normalizedName, 256, nameof(normalizedName)); Required(concurrencyStamp, 64, nameof(concurrencyStamp));
        Name = name; NormalizedName = normalizedName; ConcurrencyStamp = concurrencyStamp;
    }
    public void GrantPermission(Guid permissionId)
    {
        EnsureActive(); if (permissionId == Guid.Empty) throw new ArgumentException("Permission identity cannot be empty.", nameof(permissionId));
        if (!_permissionIds.Add(permissionId)) throw new InvalidOperationException("Permission is already granted to this role.");
    }
    public void RevokePermission(Guid permissionId)
    {
        EnsureActive(); if (!_permissionIds.Remove(permissionId)) throw new InvalidOperationException("Permission is not granted to this role.");
    }
    public void Deactivate()
    {
        EnsureActive(); if (IsSystemRole) throw new InvalidOperationException("A system role cannot be deactivated.");
        IsActive = false;
    }
    private void EnsureActive() { if (!IsActive) throw new InvalidOperationException("An inactive role cannot be modified."); }
    private static void Required(string value, int max, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > max) throw new ArgumentOutOfRangeException(name);
    }
}
