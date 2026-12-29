using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Branch.Application.Organization.Devices.Errors;

/// <summary>
/// أخطاء تفعيل جهاز الفرع.
/// </summary>
public static class DeviceErrors
{
    public static readonly Error ActivationCodeRequired = Error.Validation(
        ValidationMessageKeys.Required, "The activation code is required.", nameof(DeviceActivationRequest.ActivationCode));

    public static readonly Error InvalidActivationCode = Error.Conflict(
        DeviceActivationErrorCodes.InvalidActivationCode, "The activation code is wrong, used or expired.");
}
