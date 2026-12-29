using Branch.Application.Inventory.Warehouses.Repositories;
using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Inventory.Warehouses.Repositories;

/// <summary>
/// يحمّل المستودع مع مواقعه ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class WarehouseRepository(IBaseRepository<Warehouse> repository) : IWarehouseRepository
{
    public Task<Warehouse?> GetByIdAsync(Guid warehouseId, CancellationToken cancellationToken)
        => repository.Query().Include(x => x.Locations).FirstOrDefaultAsync(x => x.Id == warehouseId, cancellationToken);

    public async Task<IReadOnlyList<Warehouse>> GetByLocationIdsAsync(
        IReadOnlyCollection<Guid> locationIds, CancellationToken cancellationToken)
        => await repository.Query().Include(x => x.Locations)
            .Where(x => x.Locations.Any(l => locationIds.Contains(l.Id)))
            .ToListAsync(cancellationToken);

    public async Task<(bool CodeExists, bool DefaultExists)> CheckNewWarehouseAsync(string code, CancellationToken cancellationToken)
    {
        var found = await repository.Query().AsNoTracking()
            .Where(x => x.Code == code || (x.IsDefault && x.IsActive))
            .Select(x => new { SameCode = x.Code == code, ActiveDefault = x.IsDefault && x.IsActive })
            .ToListAsync(cancellationToken);
        return (found.Any(x => x.SameCode), found.Any(x => x.ActiveDefault));
    }

    public void Add(Warehouse warehouse) => repository.Add(warehouse);
}
