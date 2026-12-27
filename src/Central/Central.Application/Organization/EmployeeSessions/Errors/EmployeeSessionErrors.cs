using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.EmployeeSessions.Errors;

/// <summary>
/// أخطاء الدخول والجلسة؛ رفض بيانات الدخول برسالة واحدة حتى لا يُعرف أي الحسابات موجود أو مقفل.
/// </summary>
internal static class EmployeeSessionErrors
{
    public const string RuleViolation = "EmployeeSession.RuleViolation";

    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "EmployeeSession.InvalidCredentials",
        "The user name or password is incorrect, or the account is temporarily locked.");

    public static readonly Error NotSignedIn = Error.Unauthorized(
        "EmployeeSession.NotSignedIn", "The session has ended. Sign in again.");

    public static readonly Error EmployeeNotActive = Error.Forbidden(
        "EmployeeSession.EmployeeNotActive", "This employee account is not active.");

    public static readonly Error BranchNotAvailable = Error.Forbidden(
        "EmployeeSession.BranchNotAvailable", "You cannot work in this branch, or you have no active branch assignment.");
}
