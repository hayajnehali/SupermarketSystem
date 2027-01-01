namespace Branch.Application.Organization.EmployeeSessions.DTOs;

/// <summary>جلسة الموظف الحالية في الفرع: من هو، وعلى أي جهاز، وصلاحياته.</summary>
public sealed record EmployeeSessionResponse(
    Guid EmployeeId,
    string EmployeeNumber,
    string FullName,
    Guid BranchId,
    string DeviceCode,
    DateTime ExpiresAtUtc,
    bool SignedInOffline,
    IReadOnlyList<string> Permissions);
