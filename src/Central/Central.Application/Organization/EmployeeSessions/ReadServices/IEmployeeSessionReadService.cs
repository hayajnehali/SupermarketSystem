using Central.Application.Organization.EmployeeSessions.DTOs;
using Central.Application.Organization.EmployeeSessions.Filters;
using Central.Application.Organization.EmployeeSessions.Models;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.EmployeeSessions.ReadServices;

/// <summary>Read-only session queries, including the check that authenticates every request.</summary>
public interface IEmployeeSessionReadService
{
    /// <summary>
    /// The verified identity and permissions of one request. Fails as not signed in when the session has ended,
    /// or when the employee is not active or no longer works in the branch.
    /// With a temporary password, the permissions are empty.
    /// </summary>
    Task<Result<SessionAccess>> GetSessionAccessAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>The session with its employee and available branches; the access is the one already verified for this request.</summary>
    Task<Result<EmployeeSessionResponse>> GetCurrentAsync(
        Guid sessionId, EffectiveAccess access, CancellationToken cancellationToken);

    Task<Result<PagedResult<EmployeeSessionSummaryResponse>>> SearchAsync(
        EmployeeSessionFilter filter, CancellationToken cancellationToken);
}
