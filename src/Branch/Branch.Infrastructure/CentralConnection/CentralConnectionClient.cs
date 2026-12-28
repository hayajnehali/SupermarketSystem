using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Branch.Application.CentralConnection;
using Branch.Application.Organization.Devices.Errors;
using Microsoft.Extensions.Options;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Api;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Branch.Infrastructure.CentralConnection;

/// <summary>
/// ينفّذ طلبات الفرع إلى المركز عبر HTTP بمفتاح الفرع، ويحوّل انقطاع الاتصال والرفض إلى Result.
/// </summary>
internal sealed class CentralConnectionClient : ICentralConnection
{
    private const string KeyScheme = "BranchKey";
    private const string InvalidActivationCode = "RegisteredDevice.InvalidActivationCode";

    private readonly HttpClient _http;

    public CentralConnectionClient(HttpClient http, IOptions<CentralConnectionOptions> options)
    {
        _http = http;
        _http.BaseAddress = options.Value.BaseAddress;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(KeyScheme, options.Value.BranchKey);
    }

    public Task<Result<BranchAccessSnapshotResponse>> GetAccessSnapshotAsync(
        BranchAccessSnapshotRequest request, CancellationToken cancellationToken)
        => PostAsync<BranchAccessSnapshotRequest, BranchAccessSnapshotResponse>("access-snapshot", request, cancellationToken);

    public async Task<Result<DeviceActivationResponse>> ActivateDeviceAsync(
        DeviceActivationRequest request, CancellationToken cancellationToken)
        => await PostAsync<DeviceActivationRequest, DeviceActivationResponse>("device-activations", request, cancellationToken);

    private async Task<Result<TResponse>> PostAsync<TRequest, TResponse>(
        string endpoint, TRequest request, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.PostAsJsonAsync($"api/BranchSynchronization/{endpoint}", request, cancellationToken);
            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<ApiResponse<TResponse>>(cancellationToken) is { Data: { } data }
                    ? Result<TResponse>.Success(data)
                    : throw new JsonException("Central sent a success without data.");
            return Result<TResponse>.Failure(await ReadErrorAsync(response, cancellationToken));
        }
        catch (HttpRequestException)
        {
            return Result<TResponse>.Failure(CentralConnectionErrors.Unavailable);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The request timed out; a cancellation by the caller is not an answer about Central.
            return Result<TResponse>.Failure(CentralConnectionErrors.Unavailable);
        }
    }

    private static async Task<Error> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return CentralConnectionErrors.KeyRejected;
        if (response.StatusCode >= HttpStatusCode.InternalServerError)
            return CentralConnectionErrors.Unavailable;

        // A proxy in between can answer without the envelope of Central.
        if (response.Content.Headers.ContentType?.MediaType != "application/json")
            return CentralConnectionErrors.Refused(response.StatusCode.ToString());
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<JsonElement?>>(cancellationToken);
        var code = envelope?.Errors is [var first, ..] ? first.Code : response.StatusCode.ToString();
        return code == InvalidActivationCode ? DeviceErrors.InvalidActivationCode : CentralConnectionErrors.Refused(code);
    }
}
