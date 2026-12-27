using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Api;

namespace Supermarket.Infrastructure.Shared.Api;

/// <summary>
/// المكان الوحيد الذي يبني غلاف الفشل لكل أنواع الأخطاء، ويضع معرّف التتبع في ترويسة الاستجابة.
/// </summary>
internal static class ApiErrorResponses
{
    private const string TraceHeader = "X-Trace-Id";

    /// <summary>Writes the generic envelope for the status code already set on the response.</summary>
    public static Task WriteAsync(HttpContext httpContext)
    {
        var (code, message) = Describe(httpContext.Response.StatusCode);
        AddTraceHeader(httpContext);
        return httpContext.Response.WriteAsJsonAsync(ApiResponse.Fail(message, new ApiError(code, message)));
    }

    /// <summary>
    /// One general error speaks for the whole response; field errors are listed under the generic message.
    /// The description of an unexpected error is never shown.
    /// </summary>
    public static ObjectResult FromErrors(HttpContext httpContext, int status, IReadOnlyList<Error> errors)
    {
        var (code, message) = Describe(status);
        var body = status == StatusCodes.Status500InternalServerError
            ? ApiResponse.Fail(message, new ApiError(code, message))
            : ApiResponse.Fail(
                errors is [{ Field: null } single] ? single.Description : message,
                [.. errors.Select(x => new ApiError(x.Code, x.Description, x.Field is null ? null : FieldName(x.Field)))]);
        AddTraceHeader(httpContext);
        return new ObjectResult(body) { StatusCode = status };
    }

    public static IActionResult FromModelState(ActionContext context)
    {
        var errors = context.ModelState
            .SelectMany(entry => entry.Value!.Errors.Select(error => new ApiError(
                ApiErrorCodes.Validation,
                string.IsNullOrEmpty(error.ErrorMessage) ? "The value is not valid." : error.ErrorMessage,
                FieldName(entry.Key))))
            .ToArray();
        AddTraceHeader(context.HttpContext);
        return new BadRequestObjectResult(ApiResponse.Fail(Describe(StatusCodes.Status400BadRequest).Message, errors));
    }

    private static (string Code, string Message) Describe(int status) => status switch
    {
        StatusCodes.Status400BadRequest => (ApiErrorCodes.Validation, "The request is not valid."),
        StatusCodes.Status401Unauthorized => (ApiErrorCodes.Unauthenticated, "Sign in to continue."),
        StatusCodes.Status403Forbidden => (ApiErrorCodes.Forbidden, "You do not have permission for this operation."),
        StatusCodes.Status404NotFound => (ApiErrorCodes.NotFound, "The requested resource does not exist."),
        StatusCodes.Status409Conflict => (ApiErrorCodes.Conflict, "The operation conflicts with the current state."),
        < 500 => (ApiErrorCodes.RequestRejected, "The request could not be accepted."),
        _ => (ApiErrorCodes.Unexpected, "An unexpected error occurred.")
    };

    // Model state keys are JSON paths ("$.name.english") or CLR names ("PageSize"); clients see JSON names only.
    private static string? FieldName(string key)
    {
        var path = key.StartsWith('$') ? key[1..].TrimStart('.') : key;
        return path.Length == 0
            ? null
            : string.Join('.', path.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
    }

    private static void AddTraceHeader(HttpContext httpContext)
        => httpContext.Response.Headers[TraceHeader] = Activity.Current?.Id ?? httpContext.TraceIdentifier;
}
