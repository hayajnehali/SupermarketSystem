using Supermarket.Infrastructure.Shared.Security;

namespace Branch.Api.Security;

/// <summary>
/// يحدّ محاولات دخول الموظفين من الجهاز الواحد في الفرع، إضافة إلى قفل الحساب المؤقت في المركز.
/// </summary>
public static class SignInRateLimit
{
    public const string Policy = "sign-in";
    private const int AttemptsPerMinute = 10;

    public static IServiceCollection AddSignInRateLimit(this IServiceCollection services)
        => services.AddAddressRateLimit(Policy, AttemptsPerMinute);
}
