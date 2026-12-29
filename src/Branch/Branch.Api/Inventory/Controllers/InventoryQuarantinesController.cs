using Branch.Api.Security.Permissions;
using Branch.Application.Inventory.InventoryQuarantines.DTOs;
using Branch.Application.Inventory.InventoryQuarantines.Filters;
using Branch.Application.Inventory.InventoryQuarantines.ReadServices;
using Branch.Application.Inventory.InventoryQuarantines.Requests;
using Branch.Application.Inventory.InventoryQuarantines.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Branch.Api.Inventory.Controllers;

/// <summary>
/// نقاط API لعزل البضاعة التالفة أو المنتهية، وإعادتها إلى البيع بعد الفحص.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class InventoryQuarantinesController(
    InventoryQuarantineService quarantines, IInventoryQuarantineReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = BranchPermissions.Stock.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<InventoryQuarantineResponse>>>> Search([FromQuery] InventoryQuarantineFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{quarantineId:guid}")]
    [Authorize(Policy = BranchPermissions.Stock.View)]
    public async Task<ActionResult<ApiResponse<InventoryQuarantineResponse>>> Get(Guid quarantineId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(quarantineId, cancellationToken));

    [HttpPost]
    [Authorize(Policy = BranchPermissions.Quarantines.Create)]
    public async Task<IActionResult> Create(InventoryQuarantineRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await quarantines.QuarantineAsync(request, cancellationToken), nameof(Get), quarantineId => new { quarantineId });

    [HttpPost("{quarantineId:guid}/release")]
    [Authorize(Policy = BranchPermissions.Quarantines.Release)]
    public async Task<IActionResult> Release(Guid quarantineId, QuarantineReleaseRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await quarantines.ReleaseAsync(quarantineId, request, cancellationToken));
}
