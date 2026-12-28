using System.Security.Claims;
using Central.Application.Organization.EmployeeSessions.Models;
using Central.Application.Organization.EmployeeSessions.ReadServices;
using Central.Application.Organization.EmployeeSessions.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Supermarket.Infrastructure.Shared.Security;

namespace Central.Api.Security.Authentication;

/// <summary>
/// دخول موظفي المركز بكوكي محمية تحمل معرّف الجلسة فقط؛ الهوية والصلاحيات تُقرأ من قاعدة البيانات مع كل طلب (TD-56).
/// </summary>
public static class SessionAuthentication
{
    private const string Scheme = "CentralEmployeeSession";
    private const string SessionIdClaim = "session_id";
    private const string TemporaryPasswordClaim = "temporary_password";

    /// <summary>A signed-in employee who has replaced the temporary password; for actions without their own permission.</summary>
    public const string OwnPasswordPolicy = "own-password";

    public static IServiceCollection AddSessionAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(Scheme).AddCookie(Scheme, options =>
        {
            // The __Host- prefix makes browsers insist on HTTPS, this exact host and the root path.
            options.Cookie.Name = "__Host-central-session";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = EmployeeSessionService.AbsoluteLifetime;
            options.SlidingExpiration = false;
            options.Events.OnValidatePrincipal = ValidateAsync;
            options.Events.OnRedirectToLogin = context => Respond(context.Response, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => Respond(context.Response, StatusCodes.Status403Forbidden);
        });
        services.AddAuthorizationBuilder().AddPolicy(OwnPasswordPolicy, policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(context => !context.User.HasClaim(x => x.Type == TemporaryPasswordClaim)));
        return services;
    }

    public static Task StartSessionAsync(this HttpContext context, Guid sessionId)
        => context.SignInAsync(Scheme, new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(SessionIdClaim, sessionId.ToString())], Scheme)));

    public static Task EndSessionAsync(this HttpContext context) => context.SignOutAsync(Scheme);

    /// <summary>The verified session of an authenticated request.</summary>
    public static Guid SessionId(this ClaimsPrincipal principal)
        => ReadSessionId(principal) ?? throw new InvalidOperationException("The request has no verified session.");

    /// <summary>The access that was verified for this request.</summary>
    public static EffectiveAccess EffectiveAccess(this ClaimsPrincipal principal)
        => new(principal.HasClaim(x => x.Type == TemporaryPasswordClaim),
            [.. principal.FindAll(PermissionAuthorizationExtensions.PermissionClaim).Select(x => x.Value)]);

    private static Guid? ReadSessionId(ClaimsPrincipal? principal)
        => Guid.TryParse(principal?.FindFirst(SessionIdClaim)?.Value, out var id) ? id : null;

    private static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var http = context.HttpContext;
        var reads = http.RequestServices.GetRequiredService<IEmployeeSessionReadService>();
        if (ReadSessionId(context.Principal) is not { } sessionId
            || await reads.GetAccessAsync(sessionId, http.RequestAborted) is not { IsSuccess: true } access)
        {
            context.RejectPrincipal();
            return;
        }

        var principal = ToPrincipal(access.Data);
        context.ReplacePrincipal(principal);
        if (!access.Data.ActivityIsDue)
            return;

        // The save is audited, so the verified employee must already be the current user.
        http.User = principal;
        // A separate scope keeps a lost race with a parallel request out of the DbContext of this request.
        await using var scope = http.RequestServices.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<EmployeeSessionService>()
            .RecordActivityAsync(sessionId, http.RequestAborted);
    }

    private static ClaimsPrincipal ToPrincipal(SessionAccess access)
    {
        var identity = new ClaimsIdentity(Scheme);
        identity.AddClaim(new Claim(SessionIdClaim, access.SessionId.ToString()));
        identity.AddClaim(new Claim("sub", access.UserId.ToString()));
        identity.AddClaim(new Claim("employee_id", access.EmployeeId.ToString()));
        if (access.ActiveBranchId is { } branchId)
            identity.AddClaim(new Claim("branch_id", branchId.ToString()));
        if (access.DeviceId is { } deviceId)
            identity.AddClaim(new Claim("device_id", deviceId.ToString()));
        if (access.MustChangePassword)
            identity.AddClaim(new Claim(TemporaryPasswordClaim, "true"));
        identity.AddClaims(access.Permissions.Select(x => new Claim(PermissionAuthorizationExtensions.PermissionClaim, x)));
        return new ClaimsPrincipal(identity);
    }

    private static Task Respond(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}
