using Branch.Application.Organization.EmployeeSessions.DTOs;
using Branch.Application.Organization.EmployeeSessions.Models;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Organization.EmployeeSessions.ReadServices;

/// <summary>
/// Reads branch sessions. A session is valid only together with the credential of the device that opened it.
/// </summary>
public interface IEmployeeSessionReadService
{
    /// <summary>Runs with every authenticated request.</summary>
    Task<Result<SessionAccess>> GetSessionAccessAsync(Guid sessionId, string? deviceCredential, CancellationToken cancellationToken);

    /// <summary>The session of the current request, whose permissions were already verified.</summary>
    Task<Result<EmployeeSessionResponse>> GetCurrentAsync(
        Guid sessionId, IReadOnlyList<string> permissions, CancellationToken cancellationToken);
}
