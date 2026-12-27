using Central.Application.Organization.EmployeeSessions.DTOs;

namespace Central.Application.Organization.EmployeeSessions.ReadServices;

/// <summary>
/// Read-only session queries that project straight to their results without loading the aggregates.
/// </summary>
public interface IEmployeeSessionReadService
{
    /// <summary>
    /// The effective permissions, or null when the employee is not active or no longer works in the branch.
    /// Without a branch, only a central administrator has access.
    /// A permission revoked for the employee is excluded even when the role grants it.
    /// </summary>
    Task<IReadOnlyList<string>?> GetPermissionsAsync(
        Guid employeeId, Guid? branchId, DateTime atUtc, CancellationToken cancellationToken);

    /// <summary>The session with its employee and available branches; permissions are left to the caller.</summary>
    Task<EmployeeSessionResponse?> GetSessionAsync(Guid sessionId, DateTime atUtc, CancellationToken cancellationToken);
}
