using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Supermarket.Infrastructure.Shared.Security;

/// <summary>
/// يحمي طلبات التعديل من CSRF: المتصفح يخبر عن مصدر الطلب، وأي مصدر غير واجهة هذا المضيف نفسه يُرفض.
/// </summary>
/// <remarks>
/// It complements the SameSite=Strict cookie, which still accepts requests from other hosts of the same site.
/// Clients that are not browsers send neither header and carry no ambient cookie.
/// </remarks>
public static class CrossOriginProtection
{
    public static void UseCrossOriginProtection(this WebApplication app)
        => app.Use((context, next) =>
        {
            if (!ChangesState(context.Request.Method) || IsSameOrigin(context.Request))
                return next(context);

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        });

    private static bool ChangesState(string method)
        => !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method);

    private static bool IsSameOrigin(HttpRequest request)
    {
        var site = request.Headers["Sec-Fetch-Site"].ToString();
        if (site.Length > 0)
            return site is "same-origin" or "none";

        var origin = request.Headers.Origin.ToString();
        return origin.Length == 0
            || (Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                && string.Equals(uri.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase));
    }
}
