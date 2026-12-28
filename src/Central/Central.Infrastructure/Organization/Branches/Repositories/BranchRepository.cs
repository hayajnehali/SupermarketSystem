using Central.Application.Organization.Branches.Repositories;
using Central.Domain.Organization.Branches;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.Branches.Repositories;

/// <summary>
/// ينفّذ فحوص الفرع اللازمة للكتابة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchRepository(IBaseRepository<Branch> repository) : IBranchRepository
{
    public Task<Branch?> GetByIdAsync(Guid branchId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(branchId, cancellationToken);

    public Task<bool> ExistsByCodeAsync(string branchCode, CancellationToken cancellationToken)
        => repository.ExistsAsync(x => x.BranchCode == branchCode, cancellationToken);

    public Task<bool> IsActiveByIdAsync(Guid branchId, CancellationToken cancellationToken)
        => repository.ExistsAsync(x => x.Id == branchId && x.Status == BranchStatus.Active, cancellationToken);

    public void Add(Branch branch) => repository.Add(branch);
}
