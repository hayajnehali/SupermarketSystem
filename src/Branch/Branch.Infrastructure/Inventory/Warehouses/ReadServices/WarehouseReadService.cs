using System.Linq.Expressions;
using Branch.Application.Inventory.Warehouses.DTOs;
using Branch.Application.Inventory.Warehouses.Errors;
using Branch.Application.Inventory.Warehouses.ReadServices;
using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Inventory.Warehouses.ReadServices;

/// <summary>
/// يقرأ مستودعات الفرع ومواقعها بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class WarehouseReadService(IBaseRepository<Warehouse> warehouses) : IWarehouseReadService
{
    private static readonly Expression<Func<Warehouse, WarehouseResponse>> ToWarehouse = x => new WarehouseResponse(
        x.Id, x.Code, x.Name, x.IsDefault, x.IsActive,
        x.Locations.OrderBy(l => l.Code).ThenBy(l => l.Id)
            .Select(l => new WarehouseLocationResponse(l.Id, l.Code, l.Name, l.Type, l.IsSellableLocation, l.ParentLocationId, l.IsActive))
            .ToList());

    public async Task<Result<IReadOnlyList<WarehouseResponse>>> GetAllAsync(CancellationToken cancellationToken)
        => Result<IReadOnlyList<WarehouseResponse>>.Success(
            await warehouses.Query().AsNoTracking().OrderBy(x => x.Code).Select(ToWarehouse).ToListAsync(cancellationToken));

    public async Task<Result<WarehouseResponse>> GetAsync(Guid warehouseId, CancellationToken cancellationToken)
        => await warehouses.Query().AsNoTracking().Where(x => x.Id == warehouseId)
            .Select(ToWarehouse).FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<WarehouseResponse>.Success(found)
            : Result<WarehouseResponse>.Failure(WarehouseErrors.NotFound(warehouseId));
}
