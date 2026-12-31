using Central.Application.Organization.EmployeeSessions.Repositories;
using Supermarket.BuildingBlocks.Identity;

namespace Central.Application.Organization.EmployeeSessions.Services;

/// <summary>
/// يلغي جلسات الموظف المفتوحة كلها ضمن عملية أكبر؛ يجهّز التغيير فقط وتحفظه العملية التي استدعته.
/// </summary>
public sealed class SessionRevocation(IEmployeeSessionRepository sessions, ICurrentActor actor)
{
    public async Task RevokeAllSessionsOfUserAsync(Guid userId, string reason, DateTime atUtc, CancellationToken cancellationToken)
    {
        foreach (var session in await sessions.GetOpenByUserAsync(userId, atUtc, cancellationToken))
            session.Revoke(actor.RequireUserId(), atUtc, reason);
    }
}
