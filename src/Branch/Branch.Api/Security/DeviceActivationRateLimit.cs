using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Branch.Api.Security;

/// <summary>
/// يحدّ محاولات تفعيل الأجهزة من العنوان الواحد، لأن النقطة متاحة قبل الدخول ورمز التفعيل قصير.
/// </summary>
public static class DeviceActivationRateLimit
{
    public const string Policy = "device-activation";
    private const int AttemptsPerMinute = 5;

    public static IServiceCollection AddDeviceActivationRateLimit(this IServiceCollection services)
        => services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Policy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = AttemptsPerMinute, Window = TimeSpan.FromMinutes(1) }));
        });
}
