using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Central.Application.Organization.RegisteredDevices.Errors;

/// <summary>
/// أخطاء حالات استخدام الأجهزة المسجّلة؛ رمز التفعيل المرفوض له خطأ واحد حتى لا يُعرف سبب الرفض.
/// </summary>
public static class RegisteredDeviceErrors
{
    public const string RuleViolation = "RegisteredDevice.RuleViolation";

    public static readonly Error BranchNotAvailable = Error.Conflict(
        "RegisteredDevice.BranchNotAvailable", "The branch does not exist or is suspended.");

    public static readonly Error InvalidActivationCode = Error.Conflict(
        DeviceActivationErrorCodes.InvalidActivationCode, "The activation code is wrong, used or expired.");

    public static Error NotFound(Guid deviceId)
        => Error.NotFound("RegisteredDevice.NotFound", $"Device '{deviceId}' does not exist.");

    public static Error CodeInUse(string deviceCode)
        => Error.Conflict("RegisteredDevice.CodeInUse", $"Device code '{deviceCode}' is already in use.", deviceCode);
}
