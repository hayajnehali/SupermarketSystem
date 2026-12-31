using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Localization;

namespace Supermarket.Infrastructure.Shared.Api;

/// <summary>
/// المكان الوحيد الذي يبني غلاف الفشل لكل أنواع الأخطاء ويترجم رسائلها، ويضع معرّف التتبع في ترويسة الاستجابة.
/// </summary>
internal static class ApiErrorResponses
{
    private const string TraceHeader = "X-Trace-Id";

    /// <summary>Writes the generic envelope for the status code already set on the response.</summary>
    public static Task WriteAsync(HttpContext httpContext)
    {
        var code = GetErrorCode(httpContext.Response.StatusCode);
        var message = GetMessages(httpContext).Get(code);
        AddHeaders(httpContext);
        return httpContext.Response.WriteAsJsonAsync(ApiResponse.Fail(message, new ApiError(code, message)));
    }

    /// <summary>
    /// One general error speaks for the whole response; field errors are listed under the generic message.
    /// The description of an unexpected error is never shown.
    /// </summary>
    public static ObjectResult FromErrors(HttpContext httpContext, int status, IReadOnlyList<Error> errors)
    {
        var messages = GetMessages(httpContext);
        var code = GetErrorCode(status);
        var message = messages.Get(code);
        string Translate(Error error)
            => messages.FindOrGeneral(error.MessageKey, error.Arguments, code, error.Description);
        var body = status == StatusCodes.Status500InternalServerError
            ? ApiResponse.Fail(message, new ApiError(code, message))
            : ApiResponse.Fail(
                errors is [{ Field: null } single] ? Translate(single) : message,
                [.. errors.Select(x => new ApiError(x.Code, Translate(x), x.Field is null ? null : ToJsonFieldName(x.Field)))]);
        AddHeaders(httpContext);
        return new ObjectResult(body) { StatusCode = status };
    }

    public static IActionResult FromModelState(ActionContext context)
    {
        var messages = GetMessages(context.HttpContext);
        // An unreadable body also reports the action parameter itself as missing, under its C# name.
        var body = context.ActionDescriptor.Parameters
            .FirstOrDefault(x => x.BindingInfo?.BindingSource == BindingSource.Body)?.Name;
        var errors = context.ModelState
            .Where(entry => body is null || entry.Key != body)
            .SelectMany(entry => entry.Value!.Errors.Select(error => new ApiError(
                ApiErrorCodes.Validation,
                string.IsNullOrEmpty(error.ErrorMessage) ? messages.Get(ValidationMessageKeys.InvalidValue) : error.ErrorMessage,
                ToJsonFieldName(entry.Key))))
            .ToArray();
        if (errors.Length == 0)
            errors = [new ApiError(ApiErrorCodes.Validation, messages.Get(ValidationMessageKeys.BodyRequired))];
        AddHeaders(context.HttpContext);
        return new BadRequestObjectResult(ApiResponse.Fail(messages.Get(ApiErrorCodes.Validation), errors));
    }

    // Each of these codes is also the key of its general message.
    private static string GetErrorCode(int status) => status switch
    {
        StatusCodes.Status400BadRequest => ApiErrorCodes.Validation,
        StatusCodes.Status401Unauthorized => ApiErrorCodes.Unauthenticated,
        StatusCodes.Status403Forbidden => ApiErrorCodes.Forbidden,
        StatusCodes.Status404NotFound => ApiErrorCodes.NotFound,
        StatusCodes.Status409Conflict => ApiErrorCodes.Conflict,
        StatusCodes.Status429TooManyRequests => ApiErrorCodes.RateLimited,
        < 500 => ApiErrorCodes.RequestRejected,
        _ => ApiErrorCodes.Unexpected
    };

    private static ApiMessages GetMessages(HttpContext httpContext)
        => httpContext.RequestServices.GetRequiredService<ApiMessages>();

    // Model state keys are JSON paths ("$.name.english") or CLR names ("PageSize"); clients see JSON names only.
    private static string? ToJsonFieldName(string key)
    {
        var path = key.StartsWith('$') ? key[1..].TrimStart('.') : key;
        return path.Length == 0
            ? null
            : string.Join('.', path.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
    }

    private static void AddHeaders(HttpContext httpContext)
    {
        httpContext.Response.Headers[TraceHeader] = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        // Exception handling clears the header that the localization middleware set.
        httpContext.Response.Headers.ContentLanguage = CultureInfo.CurrentUICulture.Name;
    }
}
