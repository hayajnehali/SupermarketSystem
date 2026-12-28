using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.Branches.Errors;

/// <summary>
/// أخطاء حالات استخدام الفروع.
/// </summary>
public static class BranchErrors
{
    public const string RuleViolation = "Branch.RuleViolation";

    public static Error NotFound(Guid branchId)
        => Error.NotFound("Branch.NotFound", $"Branch '{branchId}' does not exist.");

    public static Error CodeInUse(string branchCode)
        => Error.Conflict("Branch.CodeInUse", $"Branch code '{branchCode}' is already in use.", branchCode);

    public static Error UnknownTimeZone(string timeZoneId)
        => Error.Validation("Branch.UnknownTimeZone", $"Time zone '{timeZoneId}' is not known.", "TimeZoneId");
}
