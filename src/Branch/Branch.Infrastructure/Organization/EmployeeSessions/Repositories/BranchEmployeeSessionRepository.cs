using Branch.Application.Organization.EmployeeSessions.Repositories;
using Branch.Domain.Organization.BranchEmployeeSessions;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Organization.EmployeeSessions.Repositories;

/// <summary>
/// يحمّل جلسات الفرع ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchEmployeeSessionRepository(
    IBaseRepository<BranchEmployeeSession> repository) : IBranchEmployeeSessionRepository
{
    public Task<BranchEmployeeSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(sessionId, cancellationToken);

    public async Task<IReadOnlyList<BranchEmployeeSession>> GetNotRevokedAsync(CancellationToken cancellationToken)
        => await repository.Query().Where(x => x.RevokedAtUtc == null).ToListAsync(cancellationToken);

    public void Add(BranchEmployeeSession session) => repository.Add(session);
}
