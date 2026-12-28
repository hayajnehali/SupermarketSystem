namespace Central.Application.Organization.Employees.Requests;

/// <summary>
/// Input for a new employee with an account. The branch is optional for a central administrator only.
/// The employee number and the user name never change later.
/// </summary>
public sealed record CreateEmployeeRequest(
    string EmployeeNumber,
    string FullName,
    string UserName,
    Guid RoleId,
    Guid? BranchId = null,
    DateOnly? HireDate = null,
    string? Phone = null,
    string? Email = null);
