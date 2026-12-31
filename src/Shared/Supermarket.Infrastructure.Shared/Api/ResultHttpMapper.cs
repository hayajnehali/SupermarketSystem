using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Api;

namespace Supermarket.Infrastructure.Shared.Api;

/// <summary>
/// المكان الوحيد الذي يحوّل Result إلى استجابة HTTP، فلا تفحص Controllers الأخطاء بنفسها.
/// </summary>
public static class ResultHttpMapper
{
    /// <summary>200 with the data, or the failure response.</summary>
    public static ActionResult<ApiResponse<T>> ToOk<T>(this ControllerBase controller, Result<T> result)
        => result.IsSuccess ? controller.Ok(ApiResponse.Ok(result.Data)) : ToErrorResult(controller, result);

    /// <summary>201 with the new identity and its Location, or the failure response.</summary>
    public static IActionResult ToCreated(
        this ControllerBase controller, Result<Guid> result, string getAction, Func<Guid, object> routeValues)
        => result.IsSuccess
            ? controller.CreatedAtAction(getAction, routeValues(result.Data), ApiResponse.Ok(new { id = result.Data }))
            : ToErrorResult(controller, result);

    /// <summary>201 with the given data and the Location of the new item, or the failure response.</summary>
    public static ActionResult<ApiResponse<T>> ToCreated<T>(
        this ControllerBase controller, Result<T> result, string getAction, Func<T, object> routeValues)
        => result.IsSuccess
            ? controller.CreatedAtAction(getAction, routeValues(result.Data), ApiResponse.Ok(result.Data))
            : ToErrorResult(controller, result);

    /// <summary>204, or the failure response.</summary>
    public static IActionResult ToNoContent(this ControllerBase controller, Result result)
        => result.IsSuccess ? controller.NoContent() : ToErrorResult(controller, result);

    private static ObjectResult ToErrorResult(ControllerBase controller, Result result)
        => ApiErrorResponses.FromErrors(controller.HttpContext, ToStatusCode(result.Errors[0].Type), result.Errors);

    private static int ToStatusCode(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };
}
