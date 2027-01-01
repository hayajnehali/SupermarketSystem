using Branch.Api.Security.Permissions;
using Branch.Application.Inventory.InventoryMovements.DTOs;
using Branch.Application.Inventory.InventoryMovements.Filters;
using Branch.Application.Inventory.InventoryMovements.ReadServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

namespace Branch.Api.Inventory.Controllers;

/// <summary>
/// نقاط API لقراءة دفتر حركات المخزون؛ لا تُعدَّل الحركة ولا تُحذف.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class InventoryMovementsController(IInventoryMovementReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = BranchPermissions.Stock.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<InventoryMovementSummaryResponse>>>> Search([FromQuery] InventoryMovementFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{movementId:guid}")]
    [Authorize(Policy = BranchPermissions.Stock.View)]
    public async Task<ActionResult<ApiResponse<InventoryMovementResponse>>> Get(Guid movementId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(
            movementId, User.GetPermissions().Contains(BranchPermissions.Stock.ViewCosts), cancellationToken));
}
