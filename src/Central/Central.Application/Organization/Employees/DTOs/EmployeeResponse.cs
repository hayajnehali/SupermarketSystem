using Central.Domain.Organization.Employees;

namespace Central.Application.Organization.Employees.DTOs;

/// <summary>ملف الموظف وحسابه ودوره وتعييناته وقرارات صلاحياته، الحالية والسابقة.</summary>
public sealed record EmployeeResponse(
    Guid Id,
    string EmployeeNumber,
    string FullName,
    string UserName,
    string? Phone,
    string? Email,
    EmployeeStatus Status,
    DateOnly? HireDate,
    DateOnly? EndDate,
    Guid? RoleId,
    string? RoleCode,
    bool MustChangePassword,
    DateTimeOffset? LockedUntilUtc,
    IReadOnlyList<BranchAssignmentResponse> Assignments,
    IReadOnlyList<PermissionDecisionResponse> PermissionDecisions);
