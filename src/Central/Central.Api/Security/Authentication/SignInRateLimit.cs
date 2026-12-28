using Supermarket.Infrastructure.Shared.Security;

namespace Central.Api.Security.Authentication;

/// <summary>
/// يحدّ محاولات الدخول من العنوان الواحد، إضافة إلى قفل الحساب المؤقت.
/// </summary>
public static class SignInRateLimit
{
    public const string Policy = "sign-in";
    private const int AttemptsPerMinute = 20;

    public static IServiceCollection AddSignInRateLimit(this IServiceCollection services)
        => services.AddAddressRateLimit(Policy, AttemptsPerMinute);
}
