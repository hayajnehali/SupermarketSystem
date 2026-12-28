namespace Central.Application.Organization.EmployeeSessions.DTOs;

/// <summary>جلسة موظف كما تظهر للإدارة المركزية.</summary>
public sealed record EmployeeSessionSummaryResponse(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNumber,
    string FullName,
    Guid? ActiveBranchId,
    DateTime IssuedAtUtc,
    DateTime LastActivityAtUtc,
    DateTime ExpiresAtUtc,
    bool IsOpen,
    DateTime? RevokedAtUtc,
    Guid? RevokedByUserId,
    string? RevocationReason);
