using Central.Application.Organization.Permissions.DTOs;

namespace Central.Application.Organization.Roles.DTOs;

/// <summary>الدور مع صلاحياته.</summary>
public sealed record RoleResponse(
    Guid Id, string RoleCode, string Name, bool IsActive, IReadOnlyList<PermissionResponse> Permissions);
