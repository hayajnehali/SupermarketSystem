using Central.Domain.Organization.Employees;

namespace Central.Application.Organization.Employees.DTOs;

/// <summary>ملخص الموظف في قوائم البحث.</summary>
public sealed record EmployeeSummaryResponse(
    Guid Id, string EmployeeNumber, string FullName, string UserName, EmployeeStatus Status, string? RoleCode);
