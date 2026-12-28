namespace Central.Application.Organization.Employees.Models;

/// <summary>
/// The parts of an employee that a use case loads: every part that its Domain rule reads or changes, and no other.
/// </summary>
[Flags]
public enum EmployeeParts
{
    None = 0,
    Assignments = 1,
    PermissionGrants = 2
}
