using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.Employees.Errors;

/// <summary>
/// أخطاء حالات استخدام الموظفين ووصولهم.
/// </summary>
public static class EmployeeErrors
{
    public const string RuleViolation = "Employee.RuleViolation";

    public static readonly Error OwnAccount = Error.Conflict(
        "Employee.OwnAccount", "Administrators cannot do this to their own account.");

    public static readonly Error BranchNotAvailable = Error.Conflict(
        "Employee.BranchNotAvailable", "The branch does not exist or is suspended.");

    public static readonly Error BranchRequired = Error.Validation(
        "Employee.BranchRequired", "Only a central administrator can work without a branch.", "BranchId");

    public static readonly Error RoleNotAvailable = Error.Conflict(
        "Employee.RoleNotAvailable", "The role does not exist or is inactive.");

    public static readonly Error PermissionNotAvailable = Error.Conflict(
        "Employee.PermissionNotAvailable", "The permission does not exist or is inactive.");

    public static readonly Error AdministratorPermissionsFixed = Error.Conflict(
        "Employee.AdministratorPermissionsFixed", "No permission can be withdrawn from a central administrator.");

    public static readonly Error EffectiveInPast = Error.Validation(
        "Employee.EffectiveInPast", "The effective time cannot be in the past.", "EffectiveFromUtc");

    public static Error NotFound(Guid employeeId)
        => Error.NotFound("Employee.NotFound", $"Employee '{employeeId}' does not exist.");

    public static Error NumberInUse(string employeeNumber)
        => Error.Conflict("Employee.NumberInUse", $"Employee number '{employeeNumber}' is already in use.", employeeNumber);
}
