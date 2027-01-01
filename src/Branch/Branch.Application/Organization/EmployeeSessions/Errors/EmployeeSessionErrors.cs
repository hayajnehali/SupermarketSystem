using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Branch.Application.Organization.EmployeeSessions.Errors;

/// <summary>
/// أخطاء الدخول والجلسة في الفرع؛ الرفض القادم من المركز يحتفظ برمزه نفسه.
/// </summary>
public static class EmployeeSessionErrors
{
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        EmployeeVerificationErrorCodes.InvalidCredentials,
        "The user name or password is incorrect, or the account is temporarily locked.");

    public static readonly Error EmployeeNotActive = Error.Forbidden(
        EmployeeVerificationErrorCodes.EmployeeNotActive, "This employee account is not active.");

    public static readonly Error BranchNotAvailable = Error.Forbidden(
        EmployeeVerificationErrorCodes.BranchNotAvailable, "The employee has no current assignment to this branch.");

    public static readonly Error PasswordChangeRequired = Error.Forbidden(
        EmployeeVerificationErrorCodes.PasswordChangeRequired, "Replace the temporary password in Central first.");

    public static readonly Error DeviceNotActive = Error.Forbidden(
        "EmployeeSession.DeviceNotActive", "This device is not active in the branch.");

    public static readonly Error AccessNotReceived = Error.Conflict(
        "EmployeeSession.AccessNotReceived", "The access of this employee has not arrived from Central yet, or it is too old.");

    /// <summary>The same answer for every reason, so that it does not tell which employees exist.</summary>
    public static readonly Error OfflineSignInRefused = Error.Unauthorized(
        "EmployeeSession.OfflineSignInRefused",
        "Central cannot be reached, and the user name or password is incorrect, the employee is locked, or did not sign in here in the last 24 hours.");

    public static readonly Error ClockNotTrusted = Error.Conflict(
        "EmployeeSession.ClockNotTrusted", "The clock of this server went back or was not watched, so an offline sign-in waits for Central.");

    public static readonly Error NotSignedIn = Error.Unauthorized(
        "EmployeeSession.NotSignedIn", "The session has ended. Sign in again.");

    /// <summary>The rejection of Central that has this code, or null when the employee cannot act on it.</summary>
    public static Error? FromCentral(string code)
        => Array.Find([InvalidCredentials, EmployeeNotActive, BranchNotAvailable, PasswordChangeRequired], x => x.Code == code);
}
