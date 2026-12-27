using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Supermarket.Infrastructure.Shared.Api;

/// <summary>
/// يعالج الأخطاء غير المتوقعة فقط: يسجّلها ويعيد 500 دون تفاصيل. حالات الفشل المتوقعة تصل عبر Result.
/// </summary>
internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // The server raises this one for malformed or oversized requests, with the status to return.
        if (exception is BadHttpRequestException badRequest)
        {
            httpContext.Response.StatusCode = badRequest.StatusCode;
        }
        else
        {
            logger.LogError(exception, "Unhandled exception while processing the request.");
            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        }

        await ApiErrorResponses.WriteAsync(httpContext);
        return true;
    }
}
