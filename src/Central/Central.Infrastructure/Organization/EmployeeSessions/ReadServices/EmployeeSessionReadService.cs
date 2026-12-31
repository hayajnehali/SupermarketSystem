using Central.Application.Organization.EmployeeSessions.DTOs;
using Central.Application.Organization.EmployeeSessions.Errors;
using Central.Application.Organization.EmployeeSessions.Filters;
using Central.Application.Organization.EmployeeSessions.Models;
using Central.Application.Organization.EmployeeSessions.ReadServices;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.EmployeeSessions;
using Central.Domain.Organization.Permissions;
using Central.Domain.Organization.Roles;
using Central.Infrastructure.Identity;
using Central.Infrastructure.Organization.Employees;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Domain.Shared.Exceptions;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.EmployeeSessions.ReadServices;

/// <summary>
/// يقرأ الجلسات، ويتحقق مع كل طلب من صلاحية الجلسة ومن حالة الموظف وفرعه وصلاحياته، دون تتبّع.
/// </summary>
public sealed class EmployeeSessionReadService(
    IBaseRepository<EmployeeSession> sessions,
    IBaseRepository<Employee> employees,
    IBaseRepository<Branch> branches,
    IBaseRepository<Role> roles,
    IBaseRepository<UserRole> userRoles,
    IBaseRepository<Permission> permissions,
    UserManager<User> users,
    IClock clock) : IEmployeeSessionReadService
{
    // Storing activity on every request would write on every read and make parallel requests conflict.
    private static readonly TimeSpan ActivityInterval = TimeSpan.FromMinutes(1);

    public async Task<Result<SessionAccess>> GetSessionAccessAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow.UtcDateTime;
        if (await FindSessionWithAccessAsync(sessionId, now, cancellationToken) is not { } found || !IsValidAt(found.Session, now))
            return Result<SessionAccess>.Failure(EmployeeSessionErrors.NotSignedIn);

        var (session, access) = found;
        return Result<SessionAccess>.Success(new SessionAccess(
            session.Id, session.IdentityUserId, session.EmployeeId, session.ActiveBranchId, session.DeviceId,
            access.MustChangePassword, access.MustChangePassword ? [] : access.Permissions,
            now - session.LastActivityAtUtc >= ActivityInterval));
    }

    // The rules stay in Domain; here a broken one only means that the session has ended.
    private static bool IsValidAt(EmployeeSession session, DateTime atUtc)
    {
        try
        {
            session.EnsureValidAt(atUtc);
            return true;
        }
        catch (RuleViolationException)
        {
            return false;
        }
    }

    /// <summary>
    /// The session with the effective access, in one query, because it runs with every request.
    /// Null when the session does not exist, or the employee is not active or no longer works in the branch.
    /// Without a branch, only a central administrator has access.
    /// A permission revoked for the employee is excluded even when the role grants it.
    /// </summary>
    private Task<SessionWithAccess?> FindSessionWithAccessAsync(Guid sessionId, DateTime atUtc, CancellationToken cancellationToken)
    {
        var current = sessions.Query().Where(x => x.Id == sessionId);
        var available = branches.Query().AvailableTo(GetEmployeeOfSession(current), atUtc);
        var centralAdmins = userRoles.Query().CentralAdminUserIds(roles.Query());
        var allPermissions = permissions.Query();
        var allRoles = roles.Query();
        var allUserRoles = userRoles.Query();
        var allUsers = users.Users;

        return current.AsNoTracking()
            .Join(employees.Query(), x => x.EmployeeId, e => e.Id, (x, e) => new { Session = x, Employee = e })
            .Where(x => x.Employee.Status == EmployeeStatus.Active
                && (x.Session.ActiveBranchId == null
                    ? centralAdmins.Contains(x.Employee.UserId)
                    : available.Any(b => b.Id == x.Session.ActiveBranchId)))
            .Select(x => new SessionWithAccess(x.Session, new EffectiveAccess(
                allUsers.Any(u => u.Id == x.Employee.UserId && u.MustChangePassword),
                allPermissions.Where(p => p.IsActive
                    && !x.Employee.PermissionGrants.Any(g => g.PermissionId == p.Id
                        && g.Effect == EmployeePermissionGrantEffect.Revoke
                        && g.EffectiveFromUtc <= atUtc && (g.EffectiveToUtc == null || g.EffectiveToUtc > atUtc))
                    && (x.Employee.PermissionGrants.Any(g => g.PermissionId == p.Id
                            && g.Effect == EmployeePermissionGrantEffect.Grant
                            && g.EffectiveFromUtc <= atUtc && (g.EffectiveToUtc == null || g.EffectiveToUtc > atUtc))
                        || allRoles.Any(r => r.IsActive
                            && r.Permissions.Any(rp => rp.PermissionId == p.Id)
                            && allUserRoles.Any(ur => ur.RoleId == r.Id && ur.UserId == x.Employee.UserId))))
                .OrderBy(p => p.PermissionCode)
                .Select(p => p.PermissionCode)
                .ToList())))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private IQueryable<Employee> GetEmployeeOfSession(IQueryable<EmployeeSession> session)
        => employees.Query().Where(x => session.Any(s => s.EmployeeId == x.Id));

    private sealed record SessionWithAccess(EmployeeSession Session, EffectiveAccess Access);

    public async Task<Result<PagedResult<EmployeeSessionSummaryResponse>>> SearchAsync(
        EmployeeSessionFilter filter, CancellationToken cancellationToken)
    {
        var atUtc = clock.UtcNow.UtcDateTime;
        var idleSince = atUtc - EmployeeSession.IdleTimeout;
        var query = sessions.Query().AsNoTracking();
        if (filter.EmployeeId is { } employeeId)
            query = query.Where(x => x.EmployeeId == employeeId);
        if (filter.IsOpen is { } isOpen)
            query = query.Where(x =>
                (x.RevokedAtUtc == null && x.ExpiresAtUtc > atUtc && x.LastActivityAtUtc > idleSince) == isOpen);

        var page = await query.OrderByDescending(x => x.IssuedAtUtc).ThenBy(x => x.Id)
            .Join(employees.Query(), x => x.EmployeeId, e => e.Id, (x, e) => new { Session = x, Employee = e })
            .Select(x => new EmployeeSessionSummaryResponse(
                x.Session.Id, x.Session.EmployeeId, x.Employee.EmployeeNumber, x.Employee.FullName, x.Session.ActiveBranchId,
                x.Session.IssuedAtUtc, x.Session.LastActivityAtUtc, x.Session.ExpiresAtUtc,
                x.Session.RevokedAtUtc == null && x.Session.ExpiresAtUtc > atUtc && x.Session.LastActivityAtUtc > idleSince,
                x.Session.RevokedAtUtc,
                x.Session.RevokedByUserId, x.Session.RevocationReason))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<EmployeeSessionSummaryResponse>>.Success(page);
    }

    public async Task<Result<EmployeeSessionResponse>> GetCurrentAsync(
        Guid sessionId, EffectiveAccess access, CancellationToken cancellationToken)
    {
        var current = sessions.Query().Where(x => x.Id == sessionId);
        var available = branches.Query().AvailableTo(GetEmployeeOfSession(current), clock.UtcNow.UtcDateTime);
        var found = await current.AsNoTracking()
            .Join(employees.Query(), x => x.EmployeeId, e => e.Id, (x, e) => new
            {
                x.EmployeeId, e.EmployeeNumber, e.FullName, x.ActiveBranchId, x.ExpiresAtUtc,
                Branches = available.OrderBy(b => b.BranchCode)
                    .Select(b => new SessionBranchResponse(b.Id, b.BranchCode, b.Name))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (found is null)
            return Result<EmployeeSessionResponse>.Failure(EmployeeSessionErrors.NotSignedIn);

        return Result<EmployeeSessionResponse>.Success(new EmployeeSessionResponse(
            found.EmployeeId, found.EmployeeNumber, found.FullName, found.ActiveBranchId, found.ExpiresAtUtc,
            access.MustChangePassword, found.Branches, access.Permissions));
    }
}
