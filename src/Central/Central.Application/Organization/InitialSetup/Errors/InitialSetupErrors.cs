using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.InitialSetup.Errors;

/// <summary>
/// أخطاء الإعداد الأول.
/// </summary>
internal static class InitialSetupErrors
{
    public const string RuleViolation = "InitialSetup.RuleViolation";

    public static readonly Error NotDone = Error.Conflict(
        "InitialSetup.NotDone", "The initial setup has not run yet. Run the setup command first.");

    public static readonly Error AlreadyDone = Error.Conflict(
        "InitialSetup.AlreadyDone", "The system already has an account, so the initial setup cannot run again.");
}
