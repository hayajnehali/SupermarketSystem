namespace Supermarket.Contracts.Api;

/// <summary>
/// خطأ واحد برمز ثابت تقرؤه البرامج، ورسالة آمنة للعرض، واسم الحقل عند وجوده.
/// </summary>
public sealed record ApiError(string Code, string Message, string? Field = null);

/// <summary>
/// رموز الأخطاء الثابتة، مأخوذة من فئات الأخطاء المعتمدة في TD-07 وTD-09.
/// </summary>
public static class ApiErrorCodes
{
    public const string Validation = "Validation";
    public const string Unauthenticated = "Unauthenticated";
    public const string Forbidden = "Forbidden";
    public const string NotFound = "NotFound";
    public const string Conflict = "Conflict";
    public const string RateLimited = "RateLimited";
    public const string RequestRejected = "RequestRejected";
    public const string Unexpected = "Unexpected";
}
