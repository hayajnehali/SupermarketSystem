namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>The rejections that a branch can explain to the employee; both sides use the same codes.</summary>
public static class EmployeeVerificationErrorCodes
{
    public const string InvalidCredentials = "EmployeeSession.InvalidCredentials";
    public const string EmployeeNotActive = "EmployeeSession.EmployeeNotActive";
    public const string BranchNotAvailable = "EmployeeSession.BranchNotAvailable";
    public const string PasswordChangeRequired = "EmployeeSession.PasswordChangeRequired";
}
