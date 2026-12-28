using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.Roles.Errors;

/// <summary>
/// أخطاء حالات استخدام الأدوار.
/// </summary>
public static class RoleErrors
{
    public const string RuleViolation = "Role.RuleViolation";

    public static readonly Error PermissionNotAvailable = Error.Conflict(
        "Role.PermissionNotAvailable", "At least one permission does not exist or is inactive.");

    public static Error NotFound(Guid roleId) => Error.NotFound("Role.NotFound", $"Role '{roleId}' does not exist.");
}
