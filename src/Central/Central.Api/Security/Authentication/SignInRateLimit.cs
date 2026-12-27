using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Central.Api.Security.Authentication;

/// <summary>
/// يحدّ محاولات الدخول من العنوان الواحد، إضافة إلى قفل الحساب المؤقت.
/// </summary>
public static class SignInRateLimit
{
    public const string Policy = "sign-in";
    private const int AttemptsPerMinute = 20;

    public static IServiceCollection AddSignInRateLimit(this IServiceCollection services)
        => services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Policy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = AttemptsPerMinute, Window = TimeSpan.FromMinutes(1) }));
        });
}
