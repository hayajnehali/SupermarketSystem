using Central.Domain.Organization.Employees;

namespace Central.Application.Organization.Employees.DTOs;

/// <summary>قرار منح صلاحية للموظف أو سحبها خلال فترة.</summary>
public sealed record PermissionDecisionResponse(
    Guid Id,
    Guid PermissionId,
    string PermissionCode,
    EmployeePermissionGrantEffect Effect,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    string Reason,
    Guid DecidedByUserId);
