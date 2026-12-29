using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Central.Application.Organization.EmployeeSessions.Errors;

/// <summary>
/// أخطاء الدخول والجلسة؛ رفض بيانات الدخول برسالة واحدة حتى لا يُعرف أي الحسابات موجود أو مقفل.
/// </summary>
public static class EmployeeSessionErrors
{
    public const string RuleViolation = "EmployeeSession.RuleViolation";

    public static readonly Error InvalidCredentials = Error.Unauthorized(
        EmployeeVerificationErrorCodes.InvalidCredentials,
        "The user name or password is incorrect, or the account is temporarily locked.");

    public static readonly Error NotSignedIn = Error.Unauthorized(
        "EmployeeSession.NotSignedIn", "The session has ended. Sign in again.");

    public static readonly Error EmployeeNotActive = Error.Forbidden(
        EmployeeVerificationErrorCodes.EmployeeNotActive, "This employee account is not active.");

    public static readonly Error BranchNotAvailable = Error.Forbidden(
        EmployeeVerificationErrorCodes.BranchNotAvailable, "You cannot work in this branch, or you have no active branch assignment.");

    public static readonly Error PasswordChangeRequired = Error.Forbidden(
        EmployeeVerificationErrorCodes.PasswordChangeRequired, "Replace the temporary password in Central before working in the branch.");

    public static Error NotFound(Guid sessionId)
        => Error.NotFound("EmployeeSession.NotFound", $"Session '{sessionId}' does not exist.");
}
