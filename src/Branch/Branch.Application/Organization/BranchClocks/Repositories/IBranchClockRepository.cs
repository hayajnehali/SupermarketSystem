using Branch.Domain.Organization.BranchClocks;

namespace Branch.Application.Organization.BranchClocks.Repositories;

/// <summary>Persistence contract for the BranchClock aggregate root; a branch has one.</summary>
public interface IBranchClockRepository
{
    Task<BranchClock?> GetAsync(Guid branchId, CancellationToken cancellationToken);
    void Add(BranchClock clock);
}
