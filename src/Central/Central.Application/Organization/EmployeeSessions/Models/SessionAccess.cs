namespace Central.Application.Organization.EmployeeSessions.Models;

/// <summary>The trusted identity and permissions of one request, read from the session and never from the client.</summary>
public sealed record SessionAccess(
    Guid SessionId,
    Guid UserId,
    Guid EmployeeId,
    Guid? ActiveBranchId,
    Guid? DeviceId,
    bool MustChangePassword,
    IReadOnlyList<string> Permissions,
    bool ActivityIsDue);
