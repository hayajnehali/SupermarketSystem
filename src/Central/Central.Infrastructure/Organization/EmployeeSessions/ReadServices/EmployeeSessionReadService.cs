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
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Domain.Shared.Exceptions;
using Supermarket.Infrastructure.Shared.Persistence;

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

    public async Task<Result<SessionAccess>> GetAccessAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow.UtcDateTime;
        if (await sessions.GetByIdNoTrackingAsync(sessionId, cancellationToken) is not { } session
            || !IsValidAt(session, now)
            || await FindAccessAsync(session.EmployeeId, session.ActiveBranchId, now, cancellationToken)
                is not { } access)
        {
            return Result<SessionAccess>.Failure(EmployeeSessionErrors.NotSignedIn);
        }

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
    /// Null when the employee is not active or no longer works in the branch.
    /// Without a branch, only a central administrator has access.
    /// A permission revoked for the employee is excluded even when the role grants it.
    /// </summary>
    private async Task<EffectiveAccess?> FindAccessAsync(
        Guid employeeId, Guid? branchId, DateTime atUtc, CancellationToken cancellationToken)
    {
        var allowed = employees.Query().AsNoTracking()
            .Where(x => x.Id == employeeId && x.Status == EmployeeStatus.Active);
        if (branchId is { } activeBranchId)
        {
            var available = branches.Query().AvailableTo(employees.Query(), employeeId, atUtc);
            allowed = allowed.Where(x => available.Any(b => b.Id == activeBranchId));
        }
        else
        {
            var centralAdmins = userRoles.Query().CentralAdminUserIds(roles.Query());
            allowed = allowed.Where(x => centralAdmins.Contains(x.UserId));
        }

        var allPermissions = permissions.Query();
        var allRoles = roles.Query();
        var allUserRoles = userRoles.Query();
        var allUsers = users.Users;

        // One query: no row means no access, while an employee without permissions still returns an empty list.
        return await allowed
            .Select(x => new EffectiveAccess(
                allUsers.Any(u => u.Id == x.UserId && u.MustChangePassword),
                allPermissions.Where(p => p.IsActive
                    && !x.PermissionGrants.Any(g => g.PermissionId == p.Id
                        && g.Effect == EmployeePermissionGrantEffect.Revoke
                        && g.EffectiveFromUtc <= atUtc && (g.EffectiveToUtc == null || g.EffectiveToUtc > atUtc))
                    && (x.PermissionGrants.Any(g => g.PermissionId == p.Id
                            && g.Effect == EmployeePermissionGrantEffect.Grant
                            && g.EffectiveFromUtc <= atUtc && (g.EffectiveToUtc == null || g.EffectiveToUtc > atUtc))
                        || allRoles.Any(r => r.IsActive
                            && r.Permissions.Any(rp => rp.PermissionId == p.Id)
                            && allUserRoles.Any(ur => ur.RoleId == r.Id && ur.UserId == x.UserId))))
                .OrderBy(p => p.PermissionCode)
                .Select(p => p.PermissionCode)
                .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
    }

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
        var current = await (
            from session in sessions.Query().AsNoTracking()
            join employee in employees.Query() on session.EmployeeId equals employee.Id
            where session.Id == sessionId
            select new
            {
                session.EmployeeId, employee.EmployeeNumber, employee.FullName, session.ActiveBranchId, session.ExpiresAtUtc
            }).FirstOrDefaultAsync(cancellationToken);
        if (current is null)
            return Result<EmployeeSessionResponse>.Failure(EmployeeSessionErrors.NotSignedIn);

        var available = await branches.Query().AsNoTracking()
            .AvailableTo(employees.Query(), current.EmployeeId, clock.UtcNow.UtcDateTime)
            .OrderBy(x => x.BranchCode)
            .Select(x => new SessionBranchResponse(x.Id, x.BranchCode, x.Name))
            .ToListAsync(cancellationToken);
        return Result<EmployeeSessionResponse>.Success(new EmployeeSessionResponse(current.EmployeeId, current.EmployeeNumber, current.FullName,
            current.ActiveBranchId, current.ExpiresAtUtc,
            access.MustChangePassword, available, access.Permissions));
    }
}
