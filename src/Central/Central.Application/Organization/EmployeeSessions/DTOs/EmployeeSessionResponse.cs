namespace Central.Application.Organization.EmployeeSessions.DTOs;

/// <summary>جلسة الموظف الحالية: من هو، وفرعه الفعّال، والفروع المتاحة له، وصلاحياته.</summary>
public sealed record EmployeeSessionResponse(
    Guid EmployeeId,
    string EmployeeNumber,
    string FullName,
    Guid? ActiveBranchId,
    DateTime ExpiresAtUtc,
    bool MustChangePassword,
    IReadOnlyList<SessionBranchResponse> Branches,
    IReadOnlyList<string> Permissions);
