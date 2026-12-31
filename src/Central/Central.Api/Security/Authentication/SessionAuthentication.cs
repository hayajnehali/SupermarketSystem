using System.Security.Claims;
using Central.Application.Organization.EmployeeSessions.Models;
using Central.Application.Organization.EmployeeSessions.ReadServices;
using Central.Application.Organization.EmployeeSessions.Services;
using Supermarket.Infrastructure.Shared.Security;

namespace Central.Api.Security.Authentication;

/// <summary>
/// دخول موظفي المركز بكوكي الجلسة المشتركة؛ الهوية والصلاحيات تُقرأ من قاعدة البيانات مع كل طلب (TD-56).
/// </summary>
public static class SessionAuthentication
{
    internal const string TemporaryPasswordClaim = "temporary_password";

    /// <summary>A signed-in employee who has replaced the temporary password; for actions without their own permission.</summary>
    public const string OwnPasswordPolicy = "own-password";

    public static IServiceCollection AddSessionAuthentication(this IServiceCollection services)
    {
        services.AddSessionCookie<CentralSessionVerifier>(
            "CentralEmployeeSession", "central-session", EmployeeSessionService.AbsoluteLifetime);
        services.AddAuthorizationBuilder().AddPolicy(OwnPasswordPolicy, policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(context => !context.User.HasClaim(x => x.Type == TemporaryPasswordClaim)));
        return services;
    }

    /// <summary>The access that was verified for this request.</summary>
    public static EffectiveAccess GetEffectiveAccess(this ClaimsPrincipal principal)
        => new(principal.HasClaim(x => x.Type == TemporaryPasswordClaim),
            [.. principal.FindAll(PermissionAuthorizationExtensions.PermissionClaim).Select(x => x.Value)]);
}

/// <summary>
/// يتحقق من جلسة موظف المركز مع كل طلب ويحوّل وصوله إلى Claims.
/// </summary>
internal sealed class CentralSessionVerifier(
    IEmployeeSessionReadService reads, EmployeeSessionService sessions) : ISessionVerifier
{
    public async Task<VerifiedSession?> VerifySessionAsync(HttpContext context, Guid sessionId)
        => await reads.GetSessionAccessAsync(sessionId, context.RequestAborted) is { IsSuccess: true } access
            ? new VerifiedSession(ToClaims(access.Data), access.Data.ActivityIsDue)
            : null;

    // A failure means that a parallel request already changed the session.
    public Task RecordActivityAsync(Guid sessionId, CancellationToken cancellationToken)
        => sessions.RecordActivityAsync(sessionId, cancellationToken);

    private static List<Claim> ToClaims(SessionAccess access)
    {
        var claims = new List<Claim>
        {
            new("sub", access.UserId.ToString()),
            new("employee_id", access.EmployeeId.ToString())
        };
        if (access.ActiveBranchId is { } branchId)
            claims.Add(new Claim("branch_id", branchId.ToString()));
        if (access.DeviceId is { } deviceId)
            claims.Add(new Claim("device_id", deviceId.ToString()));
        if (access.MustChangePassword)
            claims.Add(new Claim(SessionAuthentication.TemporaryPasswordClaim, "true"));
        claims.AddRange(access.Permissions.Select(x => new Claim(PermissionAuthorizationExtensions.PermissionClaim, x)));
        return claims;
    }
}
