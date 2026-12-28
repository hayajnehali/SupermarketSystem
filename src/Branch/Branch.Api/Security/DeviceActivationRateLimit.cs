using Supermarket.Infrastructure.Shared.Security;

namespace Branch.Api.Security;

/// <summary>
/// يحدّ محاولات تفعيل الأجهزة من العنوان الواحد، لأن النقطة متاحة قبل الدخول ورمز التفعيل قصير.
/// </summary>
public static class DeviceActivationRateLimit
{
    public const string Policy = "device-activation";
    private const int AttemptsPerMinute = 5;

    public static IServiceCollection AddDeviceActivationRateLimit(this IServiceCollection services)
        => services.AddAddressRateLimit(Policy, AttemptsPerMinute);
}
