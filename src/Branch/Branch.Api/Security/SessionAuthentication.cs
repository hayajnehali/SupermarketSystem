using System.Security.Claims;
using Branch.Application.Organization.EmployeeSessions.Models;
using Branch.Application.Organization.EmployeeSessions.ReadServices;
using Branch.Application.Organization.EmployeeSessions.Services;
using Supermarket.Infrastructure.Shared.Security;

namespace Branch.Api.Security;

/// <summary>
/// دخول موظفي الفرع بكوكي الجلسة المشتركة؛ الجلسة صالحة على الجهاز الذي فُتحت منه فقط (TD-61).
/// </summary>
public static class SessionAuthentication
{
    public static IServiceCollection AddSessionAuthentication(this IServiceCollection services)
        => services.AddSessionCookie<BranchSessionVerifier>(
            "BranchEmployeeSession", "branch-session", EmployeeSessionService.AbsoluteLifetime);

    /// <summary>The permissions that were verified for this request.</summary>
    public static IReadOnlyList<string> GetPermissions(this ClaimsPrincipal principal)
        => [.. principal.FindAll(PermissionAuthorizationExtensions.PermissionClaim).Select(x => x.Value)];
}

/// <summary>
/// يتحقق من جلسة موظف الفرع وجهازه مع كل طلب ويحوّل وصوله إلى Claims.
/// </summary>
internal sealed class BranchSessionVerifier(
    IEmployeeSessionReadService reads, EmployeeSessionService sessions) : ISessionVerifier
{
    public async Task<VerifiedSession?> VerifySessionAsync(HttpContext context, Guid sessionId)
        => await reads.GetSessionAccessAsync(sessionId, context.Request.GetDeviceCredential(), context.RequestAborted) is { IsSuccess: true } access
            ? new VerifiedSession(ToClaims(access.Data), access.Data.ActivityIsDue)
            : null;

    // A failure means that a parallel request or a new snapshot already changed the session.
    public Task RecordActivityAsync(Guid sessionId, CancellationToken cancellationToken)
        => sessions.RecordActivityAsync(sessionId, cancellationToken);

    // The branch knows employees and no Central accounts, so the employee is also the recorded user.
    private static List<Claim> ToClaims(SessionAccess access) =>
    [
        new("sub", access.EmployeeId.ToString()),
        new("employee_id", access.EmployeeId.ToString()),
        new("branch_id", access.BranchId.ToString()),
        new("device_id", access.DeviceId.ToString()),
        .. access.Permissions.Select(x => new Claim(PermissionAuthorizationExtensions.PermissionClaim, x))
    ];
}
