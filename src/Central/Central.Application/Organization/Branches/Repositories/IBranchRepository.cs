using Central.Domain.Organization.Branches;

namespace Central.Application.Organization.Branches.Repositories;

/// <summary>Persistence contract for the Branch aggregate root.</summary>
public interface IBranchRepository
{
    Task<Branch?> GetByIdAsync(Guid branchId, CancellationToken cancellationToken);
    Task<bool> ExistsByCodeAsync(string branchCode, CancellationToken cancellationToken);
    Task<bool> IsActiveByIdAsync(Guid branchId, CancellationToken cancellationToken);
    void Add(Branch branch);
}
