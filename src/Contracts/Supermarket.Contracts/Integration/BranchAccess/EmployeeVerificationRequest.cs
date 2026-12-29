namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>The credentials that an employee entered at the branch; the branch passes them on and never keeps them.</summary>
public sealed record EmployeeVerificationRequest(string UserName, string Password)
{
    // Records print every property; a password must never reach a log.
    public override string ToString() => nameof(EmployeeVerificationRequest);
}
