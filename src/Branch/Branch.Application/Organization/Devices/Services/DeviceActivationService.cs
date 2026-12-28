using Branch.Application.CentralConnection;
using Branch.Application.Organization.Devices.Errors;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Branch.Application.Organization.Devices.Services;

/// <summary>
/// يفعّل جهازاً في الفرع برمز من المركز؛ يصل اعتماد الجهاز في الرد مرة واحدة ولا يحفظه الفرع.
/// </summary>
public sealed class DeviceActivationService(ICentralConnection central)
{
    public Task<Result<DeviceActivationResponse>> ActivateAsync(
        DeviceActivationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return string.IsNullOrWhiteSpace(request.ActivationCode)
            ? Task.FromResult(Result<DeviceActivationResponse>.Failure(DeviceErrors.ActivationCodeRequired))
            : central.ActivateDeviceAsync(request, cancellationToken);
    }
}
