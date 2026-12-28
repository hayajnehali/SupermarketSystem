using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace Supermarket.Infrastructure.Shared.Security;

/// <summary>
/// يحدّ عدد المحاولات في الدقيقة من العنوان الواحد؛ كل تطبيق يحدد اسم السياسة وعدد المحاولات.
/// </summary>
public static class AddressRateLimit
{
    public static IServiceCollection AddAddressRateLimit(
        this IServiceCollection services, string policy, int attemptsPerMinute)
        => services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(policy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = attemptsPerMinute, Window = TimeSpan.FromMinutes(1) }));
        });
}
