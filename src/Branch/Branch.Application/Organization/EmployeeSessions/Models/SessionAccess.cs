namespace Branch.Application.Organization.EmployeeSessions.Models;

/// <summary>The trusted identity and permissions of one request, read from the session and the active access snapshot.</summary>
public sealed record SessionAccess(
    Guid EmployeeId, Guid BranchId, Guid DeviceId, IReadOnlyList<string> Permissions, bool ActivityIsDue);
