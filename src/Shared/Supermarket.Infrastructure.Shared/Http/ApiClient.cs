using System.Net.Http.Json;
using System.Net.Mime;
using System.Text.Json;
using Supermarket.Contracts.Api;

namespace Supermarket.Infrastructure.Shared.Http;

/// <summary>
/// سيرفس عام لاستدعاء أي API يستخدم غلاف الاستجابة الموحّد؛ العنوان والمفتاح والمهلة تُضبط عند تسجيله، ومعنى الخطأ يحدده من يستدعيه.
/// </summary>
public sealed class ApiClient(HttpClient http)
{
    /// <summary>Throws only for a broken contract or a cancellation by the caller; an expected failure is in the answer.</summary>
    public async Task<ApiAnswer<TResponse>> PostAsync<TRequest, TResponse>(
        string path, TRequest request, CancellationToken cancellationToken)
        where TResponse : class
    {
        try
        {
            using var response = await http.PostAsJsonAsync(path, request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new ApiAnswer<TResponse>(null, await ReadFailureAsync(response, cancellationToken));

            var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<TResponse>>(cancellationToken);
            return new ApiAnswer<TResponse>(
                envelope?.Data ?? throw new JsonException($"'{path}' answered with a success without data."), null);
        }
        catch (HttpRequestException)
        {
            return NoAnswer<TResponse>();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The request timed out; a cancellation by the caller is not an answer about the other side.
            return NoAnswer<TResponse>();
        }
    }

    private static ApiAnswer<T> NoAnswer<T>() where T : class => new(null, new ApiFailure(null, null));

    private static async Task<ApiFailure> ReadFailureAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        // A proxy in between can answer without the envelope.
        var envelope = response.Content.Headers.ContentType?.MediaType == MediaTypeNames.Application.Json
            ? await response.Content.ReadFromJsonAsync<ApiResponse<JsonElement?>>(cancellationToken)
            : null;
        return new ApiFailure(response.StatusCode, envelope?.Errors is [var first, ..] ? first.Code : null);
    }
}
