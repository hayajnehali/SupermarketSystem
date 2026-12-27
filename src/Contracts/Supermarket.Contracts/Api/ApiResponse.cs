namespace Supermarket.Contracts.Api;

/// <summary>
/// الغلاف الموحّد لاستجابات Central.Api وBranch.Api.
/// </summary>
public sealed record ApiResponse<T>(bool Success, string? Message, T? Data, IReadOnlyList<ApiError>? Errors);

/// <summary>
/// ينشئ غلاف النجاح أو الفشل بشكل واحد في طبقة العرض.
/// </summary>
public static class ApiResponse
{
    public static ApiResponse<T> Ok<T>(T data) => new(true, null, data, null);

    public static ApiResponse<object> Fail(string message, params IReadOnlyList<ApiError> errors)
        => new(false, message, null, errors);
}
