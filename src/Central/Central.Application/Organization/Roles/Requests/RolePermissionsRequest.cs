namespace Central.Application.Organization.Roles.Requests;

/// <summary>The complete set of permissions that a role grants.</summary>
public sealed record RolePermissionsRequest(IReadOnlyCollection<Guid> PermissionIds);
