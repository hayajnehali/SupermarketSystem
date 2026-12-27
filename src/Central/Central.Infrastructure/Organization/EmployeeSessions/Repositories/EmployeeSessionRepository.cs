using Central.Application.Organization.EmployeeSessions.Repositories;
using Central.Domain.Organization.EmployeeSessions;
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Central.Infrastructure.Organization.EmployeeSessions.Repositories;

/// <summary>
/// يحمّل جلسات الموظف من خلال المستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class EmployeeSessionRepository(IBaseRepository<EmployeeSession> repository) : IEmployeeSessionRepository
{
    public Task<EmployeeSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(sessionId, cancellationToken);

    public Task<EmployeeSession?> GetByIdNoTrackingAsync(Guid sessionId, CancellationToken cancellationToken)
        => repository.GetByIdNoTrackingAsync(sessionId, cancellationToken);

    public Task<List<EmployeeSession>> GetOpenByUserAsync(
        Guid userId, DateTime atUtc, CancellationToken cancellationToken)
        => repository.Query()
            .Where(x => x.IdentityUserId == userId && x.RevokedAtUtc == null && x.ExpiresAtUtc > atUtc)
            .ToListAsync(cancellationToken);

    public void Add(EmployeeSession session) => repository.Add(session);
}
