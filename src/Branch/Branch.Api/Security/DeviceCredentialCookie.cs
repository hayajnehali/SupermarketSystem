namespace Branch.Api.Security;

/// <summary>
/// يحفظ اعتماد الجهاز في كوكي محمية على الجهاز نفسه؛ لا تقرؤها السكربتات ولا تُرسل إلا إلى هذا الخادم (TD-61).
/// </summary>
public static class DeviceCredentialCookie
{
    // The __Host- prefix makes browsers insist on HTTPS, this exact host and the root path.
    private const string Name = "__Host-branch-device";

    /// <summary>The longest life that browsers accept; Central ends the credential earlier when the device is revoked.</summary>
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(400);

    public static string? GetDeviceCredential(this HttpRequest request) => request.Cookies[Name];

    public static void SetDeviceCredential(this HttpResponse response, string credential)
        => response.Cookies.Append(Name, credential, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            MaxAge = Lifetime,
            IsEssential = true
        });
}
