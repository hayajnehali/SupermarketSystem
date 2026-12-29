using Branch.Api.Security.Permissions;
using Branch.Application.Inventory.Warehouses.DTOs;
using Branch.Application.Inventory.Warehouses.ReadServices;
using Branch.Application.Inventory.Warehouses.Requests;
using Branch.Application.Inventory.Warehouses.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Branch.Api.Inventory.Controllers;

/// <summary>
/// نقاط API لمستودعات الفرع ومواقع التخزين فيها.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class WarehousesController(WarehouseService warehouses, IWarehouseReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = BranchPermissions.Warehouses.View)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WarehouseResponse>>>> GetAll(CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAllAsync(cancellationToken));

    [HttpGet("{warehouseId:guid}")]
    [Authorize(Policy = BranchPermissions.Warehouses.View)]
    public async Task<ActionResult<ApiResponse<WarehouseResponse>>> Get(Guid warehouseId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(warehouseId, cancellationToken));

    [HttpPost]
    [Authorize(Policy = BranchPermissions.Warehouses.Manage)]
    public async Task<IActionResult> Create(CreateWarehouseRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await warehouses.CreateAsync(request, cancellationToken), nameof(Get), warehouseId => new { warehouseId });

    [HttpPost("{warehouseId:guid}/deactivate")]
    [Authorize(Policy = BranchPermissions.Warehouses.Manage)]
    public async Task<IActionResult> Deactivate(Guid warehouseId, CancellationToken cancellationToken)
        => this.ToNoContent(await warehouses.DeactivateAsync(warehouseId, cancellationToken));

    [HttpPost("{warehouseId:guid}/locations")]
    [Authorize(Policy = BranchPermissions.Warehouses.Manage)]
    public async Task<IActionResult> AddLocation(Guid warehouseId, WarehouseLocationRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await warehouses.AddLocationAsync(warehouseId, request, cancellationToken));

    [HttpPost("{warehouseId:guid}/locations/{locationId:guid}/deactivate")]
    [Authorize(Policy = BranchPermissions.Warehouses.Manage)]
    public async Task<IActionResult> DeactivateLocation(Guid warehouseId, Guid locationId, CancellationToken cancellationToken)
        => this.ToNoContent(await warehouses.DeactivateLocationAsync(warehouseId, locationId, cancellationToken));
}
