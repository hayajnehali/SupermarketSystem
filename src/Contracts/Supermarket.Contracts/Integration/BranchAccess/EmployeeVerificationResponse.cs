namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>The employee whose password Central checked, and who may work in the calling branch.</summary>
public sealed record EmployeeVerificationResponse(Guid EmployeeId, DateTime VerifiedAtUtc);
