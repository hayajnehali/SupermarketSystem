using Branch.Application.Abstractions;
using Branch.Application.Inventory.InventoryBalances.Repositories;
using Branch.Application.Inventory.Warehouses.Errors;
using Branch.Application.Inventory.Warehouses.Repositories;
using Branch.Application.Inventory.Warehouses.Requests;
using Branch.Domain.Inventory.Warehouses;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.Warehouses.Services;

/// <summary>
/// ينسّق إنشاء مستودعات الفرع ومواقعها وإيقافها؛ لا يوقف مكاناً ما زالت فيه بضاعة.
/// </summary>
public sealed class WarehouseService(
    IWarehouseRepository warehouses,
    IInventoryBalanceRepository balances,
    IBranchUnitOfWork unitOfWork,
    RequestValidator validator)
{
    public async Task<Result<Guid>> CreateAsync(CreateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);

        var (codeExists, defaultExists) = await warehouses.CheckNewWarehouseAsync(request.Code, cancellationToken);
        if (codeExists)
            return Result<Guid>.Failure(WarehouseErrors.CodeInUse(request.Code));
        if (request.IsDefault && defaultExists)
            return Result<Guid>.Failure(WarehouseErrors.DefaultExists);

        var warehouse = Warehouse.Create(request.Code, request.Name, request.IsDefault);
        warehouses.Add(warehouse);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(warehouse.Id) : Result<Guid>.Failure(commit.Errors);
    }

    public async Task<Result> AddLocationAsync(
        Guid warehouseId, WarehouseLocationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await LoadChangeAndSaveAsync(warehouseId, warehouse => warehouse.AddLocation(
                request.Code, request.Name, request.Type, request.IsSellableLocation, request.ParentLocationId), cancellationToken)
            : validation;
    }

    public async Task<Result> DeactivateLocationAsync(
        Guid warehouseId, Guid locationId, CancellationToken cancellationToken = default)
        => await balances.AnyStockInAsync([locationId], cancellationToken)
            ? Result.Failure(WarehouseErrors.HasStock)
            : await LoadChangeAndSaveAsync(warehouseId, warehouse => warehouse.DeactivateLocation(locationId), cancellationToken);

    public async Task<Result> DeactivateAsync(Guid warehouseId, CancellationToken cancellationToken = default)
    {
        if (await warehouses.GetByIdAsync(warehouseId, cancellationToken) is not { } warehouse)
            return Result.Failure(WarehouseErrors.NotFound(warehouseId));
        if (await balances.AnyStockInAsync([.. warehouse.Locations.Select(x => x.Id)], cancellationToken))
            return Result.Failure(WarehouseErrors.HasStock);
        return await ChangeAndSaveAsync(warehouse, x => x.Deactivate(), cancellationToken);
    }

    private async Task<Result> LoadChangeAndSaveAsync(Guid warehouseId, Action<Warehouse> change, CancellationToken cancellationToken)
        => await warehouses.GetByIdAsync(warehouseId, cancellationToken) is { } warehouse
            ? await ChangeAndSaveAsync(warehouse, change, cancellationToken)
            : Result.Failure(WarehouseErrors.NotFound(warehouseId));

    private async Task<Result> ChangeAndSaveAsync(Warehouse warehouse, Action<Warehouse> change, CancellationToken cancellationToken)
    {
        var changed = ApplicationResults.RunDomainAction(WarehouseErrors.RuleViolation, () => change(warehouse));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }
}
