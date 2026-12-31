using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Supermarket.Infrastructure.Shared.Security;

/// <summary>The trusted claims of one request, read from the stored session and never from the client.</summary>
public sealed record VerifiedSession(IReadOnlyList<Claim> Claims, bool ActivityIsDue);

/// <summary>
/// يقرأ كل تطبيق جلسته من قاعدة بياناته: التحقق مع كل طلب، وتسجيل النشاط عند حلول وقته.
/// </summary>
public interface ISessionVerifier
{
    /// <summary>The claims of a valid session, or null when it has ended.</summary>
    Task<VerifiedSession?> VerifySessionAsync(HttpContext context, Guid sessionId);

    Task RecordActivityAsync(Guid sessionId, CancellationToken cancellationToken);
}

/// <summary>
/// دخول الموظف بكوكي محمية تحمل معرّف الجلسة فقط؛ يستخدمها المركز والفرع بالطريقة نفسها (TD-56 وTD-61).
/// </summary>
public static class SessionCookie
{
    private const string SessionIdClaim = "session_id";

    /// <summary>Makes the session cookie the default way to sign in to the host.</summary>
    public static IServiceCollection AddSessionCookie<TVerifier>(
        this IServiceCollection services, string scheme, string cookieName, TimeSpan lifetime)
        where TVerifier : class, ISessionVerifier
    {
        services.AddScoped<ISessionVerifier, TVerifier>();
        services.AddAuthentication(scheme).AddCookie(scheme, options =>
        {
            // The __Host- prefix makes browsers insist on HTTPS, this exact host and the root path.
            options.Cookie.Name = $"__Host-{cookieName}";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = lifetime;
            options.SlidingExpiration = false;
            options.Events.OnValidatePrincipal = ValidateAsync;
            options.Events.OnRedirectToLogin = context => SetStatusCode(context.Response, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => SetStatusCode(context.Response, StatusCodes.Status403Forbidden);
        });
        return services;
    }

    public static Task StartSessionAsync(this HttpContext context, Guid sessionId)
        => context.SignInAsync(ToPrincipal(sessionId, []));

    public static Task EndSessionAsync(this HttpContext context) => context.SignOutAsync();

    /// <summary>The verified session of an authenticated request.</summary>
    public static Guid GetSessionId(this ClaimsPrincipal principal)
        => ReadSessionId(principal) ?? throw new InvalidOperationException("The request has no verified session.");

    private static Guid? ReadSessionId(ClaimsPrincipal? principal)
        => Guid.TryParse(principal?.FindFirst(SessionIdClaim)?.Value, out var id) ? id : null;

    private static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var http = context.HttpContext;
        if (ReadSessionId(context.Principal) is not { } sessionId
            || await http.RequestServices.GetRequiredService<ISessionVerifier>().VerifySessionAsync(http, sessionId) is not { } session)
        {
            context.RejectPrincipal();
            return;
        }

        var principal = ToPrincipal(sessionId, session.Claims);
        context.ReplacePrincipal(principal);
        if (!session.ActivityIsDue)
            return;

        // The save is audited, so the verified employee must already be the current user.
        http.User = principal;
        // A separate scope keeps a lost race with a parallel request out of the DbContext of this request.
        await using var scope = http.RequestServices.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISessionVerifier>().RecordActivityAsync(sessionId, http.RequestAborted);
    }

    private static ClaimsPrincipal ToPrincipal(Guid sessionId, IReadOnlyList<Claim> claims)
        => new(new ClaimsIdentity([new Claim(SessionIdClaim, sessionId.ToString()), .. claims], nameof(SessionCookie)));

    private static Task SetStatusCode(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}
