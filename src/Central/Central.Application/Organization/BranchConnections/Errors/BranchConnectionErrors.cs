using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.BranchConnections.Errors;

/// <summary>
/// أخطاء اتصال الفرع ومفاتيحه.
/// </summary>
public static class BranchConnectionErrors
{
    public const string RuleViolation = "BranchConnection.RuleViolation";

    public static readonly Error BranchNotAvailable = Error.Conflict(
        "BranchConnection.BranchNotAvailable", "The branch does not exist or is suspended.");

    public static Error NotFound(Guid branchId)
        => Error.NotFound("BranchConnection.NotFound", $"Branch '{branchId}' has no connection yet.");
}
