using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Central.Domain.Organization.Roles;

/// <summary>
/// ربط صلاحية بدور؛ مملوك للدور ولا يتغير إلا من خلاله.
/// </summary>
public sealed class RolePermission : EntityBase
{
    private RolePermission() { }
    public Guid RoleId { get; private set; }
    public Guid PermissionId { get; private set; }

    internal static RolePermission Create(Guid roleId, Guid permissionId) => new() { RoleId = roleId, PermissionId = permissionId };
}

/// <summary>
/// جذر تجميع الدور المرتبط بمخزن Identity؛ يدير صلاحياته بالمعرّفات ويحمي الأدوار النظامية من التعطيل العرضي.
/// </summary>
public sealed class Role : AggregateRoot
{
    /// <summary>The role that manages the system; its permissions never shrink and it always has an active holder.</summary>
    public const string CentralAdminCode = "CENTRAL_ADMIN";

    private readonly List<RolePermission> _permissions = [];
    private Role() { }
    public string RoleCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public string ConcurrencyStamp { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsSystemRole { get; private set; }
    public bool IsActive { get; private set; } = true;
    public IReadOnlyCollection<RolePermission> Permissions => _permissions.AsReadOnly();

    public static Role Create(string roleCode, string name, string normalizedName, string concurrencyStamp, bool isSystemRole, string? description = null)
    {
        EnsureRequiredText(roleCode, 50, nameof(roleCode)); EnsureRequiredText(name, 120, nameof(name)); EnsureRequiredText(normalizedName, 256, nameof(normalizedName));
        EnsureRequiredText(concurrencyStamp, 64, nameof(concurrencyStamp)); if (description?.Length > 500) throw new ArgumentOutOfRangeException(nameof(description));
        return new Role { RoleCode = roleCode, Name = name, NormalizedName = normalizedName, ConcurrencyStamp = concurrencyStamp,
            IsSystemRole = isSystemRole, Description = description };
    }
    public void Rename(string name, string normalizedName, string concurrencyStamp)
    {
        EnsureActive(); EnsureRequiredText(name, 120, nameof(name)); EnsureRequiredText(normalizedName, 256, nameof(normalizedName)); EnsureRequiredText(concurrencyStamp, 64, nameof(concurrencyStamp));
        Name = name; NormalizedName = normalizedName; ConcurrencyStamp = concurrencyStamp;
    }
    public void GrantPermission(Guid permissionId)
    {
        EnsureActive(); if (permissionId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Permission identity cannot be empty.", nameof(permissionId));
        if (_permissions.Any(x => x.PermissionId == permissionId)) throw new RuleViolationException("Role.PermissionExists", "Permission is already granted to this role.");
        _permissions.Add(RolePermission.Create(Id, permissionId));
    }
    public void RevokePermission(Guid permissionId)
    {
        EnsureActive();
        if (RoleCode == CentralAdminCode)
            throw new RuleViolationException("Role.FixedPermissions", "The permissions of the Central Admin role cannot be reduced.");
        _permissions.Remove(_permissions.SingleOrDefault(x => x.PermissionId == permissionId)
            ?? throw new RuleViolationException("Role.PermissionNotGranted", "Permission is not granted to this role."));
    }
    /// <summary>Replaces the permissions of the role with this set.</summary>
    public void SetPermissions(IReadOnlySet<Guid> permissionIds, DateTime changedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(permissionIds);
        EnsureActive();
        foreach (var removed in _permissions.Select(x => x.PermissionId).Where(x => !permissionIds.Contains(x)).ToList())
            RevokePermission(removed);
        foreach (var added in permissionIds.Where(x => _permissions.All(p => p.PermissionId != x)).ToList())
            GrantPermission(added);
        MarkUpdated(changedAtUtc);
    }

    /// <summary>
    /// Allows an administrator to lose the role or their access (BRS-ORG-020). It changes the role row, so two
    /// administrators who remove each other at the same moment conflict instead of both succeeding.
    /// </summary>
    public void RegisterAdministratorRemoval(int otherActiveAdministrators, DateTime changedAtUtc)
    {
        if (RoleCode != CentralAdminCode) throw new InvalidOperationException("Only the Central Admin role has administrators.");
        if (otherActiveAdministrators < 1)
            throw new RuleViolationException("Role.LastAdministrator", "The last active central administrator cannot lose access.");
        MarkUpdated(changedAtUtc);
    }

    public void Deactivate()
    {
        EnsureActive(); if (IsSystemRole) throw new InvalidOperationException("A system role cannot be deactivated.");
        IsActive = false;
    }
    private void MarkUpdated(DateTime atUtc)
    {
        if (atUtc.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", nameof(atUtc));
        UpdatedAtUtc = atUtc;
    }
    private void EnsureActive() { if (!IsActive) throw new RuleViolationException("Role.Inactive", "An inactive role cannot be modified."); }
    private static void EnsureRequiredText(string value, int max, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > max) throw new ArgumentOutOfRangeException(name);
    }
}
