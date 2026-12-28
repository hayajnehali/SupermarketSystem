namespace Central.Application.Organization.Employees.Models;

/// <summary>What the database knows about a new employee; without a branch, the branch counts as available.</summary>
public sealed record NewEmployeeChecks(string RoleCode, bool BranchIsAvailable, bool NumberExists);
