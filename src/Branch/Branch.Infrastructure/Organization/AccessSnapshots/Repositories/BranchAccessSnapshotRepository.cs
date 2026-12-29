using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Domain.Organization.BranchAccessSnapshots;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Organization.AccessSnapshots.Repositories;

/// <summary>
/// يحمّل نسخة الوصول الفعّالة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchAccessSnapshotRepository(
    IBaseRepository<BranchAccessSnapshot> repository) : IBranchAccessSnapshotRepository
{
    public Task<BranchAccessSnapshot?> GetActiveAsync(BranchAccessParts parts, CancellationToken cancellationToken)
    {
        var query = repository.Query();
        if (parts.HasFlag(BranchAccessParts.Employees))
            query = query.Include(x => x.Employees);
        if (parts.HasFlag(BranchAccessParts.Devices))
            query = query.Include(x => x.Devices);
        // Joining two independent lists would multiply their rows.
        return query.AsSplitQuery().FirstOrDefaultAsync(x => x.IsActive, cancellationToken);
    }

    public Task<Guid?> FindActiveDeviceAsync(string credentialThumbprint, CancellationToken cancellationToken)
        => repository.Query().AsNoTracking()
            .Where(x => x.IsActive)
            .SelectMany(x => x.Devices)
            .Where(x => x.CredentialThumbprint == credentialThumbprint && x.DeviceStatus == SnapshotDeviceStatus.Active)
            .Select(x => (Guid?)x.DeviceId)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(BranchAccessSnapshot snapshot) => repository.Add(snapshot);
}
