using Branch.Domain.Organization.BranchEmployeeSessions;

namespace Branch.Application.Organization.EmployeeSessions.Repositories;

/// <summary>Persistence contract for the BranchEmployeeSession aggregate root.</summary>
public interface IBranchEmployeeSessionRepository
{
    Task<BranchEmployeeSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>Every session that was not ended yet, including those whose time is over.</summary>
    Task<IReadOnlyList<BranchEmployeeSession>> GetNotRevokedAsync(CancellationToken cancellationToken);
    void Add(BranchEmployeeSession session);
}
