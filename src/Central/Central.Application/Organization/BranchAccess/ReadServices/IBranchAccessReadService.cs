using Supermarket.Contracts.Integration.BranchAccess;

namespace Central.Application.Organization.BranchAccess.ReadServices;

/// <summary>Read-only query for the access content that Central publishes to one branch.</summary>
public interface IBranchAccessReadService
{
    /// <summary>
    /// The active employees with a current assignment to the branch, their permissions whose code starts with
    /// "branch.", and the active devices.
    /// </summary>
    Task<BranchAccessContent> GetAccessContentAsync(Guid branchId, DateTime atUtc, CancellationToken cancellationToken);
}
