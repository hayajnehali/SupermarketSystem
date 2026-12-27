using Central.Domain.Organization.EmployeeSessions;

namespace Central.Application.Organization.EmployeeSessions.Repositories;

/// <summary>Persistence contract for the EmployeeSession aggregate root.</summary>
public interface IEmployeeSessionRepository
{
    Task<EmployeeSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken);
    Task<EmployeeSession?> GetByIdNoTrackingAsync(Guid sessionId, CancellationToken cancellationToken);
    Task<List<EmployeeSession>> GetOpenByUserAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken);
    void Add(EmployeeSession session);
}
