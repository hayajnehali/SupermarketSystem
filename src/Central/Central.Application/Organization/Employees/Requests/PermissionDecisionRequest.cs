using Central.Domain.Organization.Employees;

namespace Central.Application.Organization.Employees.Requests;

/// <summary>Grants or withdraws one permission for one employee, from now on.</summary>
public sealed record PermissionDecisionRequest(Guid PermissionId, EmployeePermissionGrantEffect Effect, string Reason);
