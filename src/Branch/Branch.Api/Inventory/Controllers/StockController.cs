using Branch.Api.Security.Permissions;
using Branch.Application.Inventory.LocationTransfers.Requests;
using Branch.Application.Inventory.LocationTransfers.Services;
using Branch.Application.Inventory.OpeningStock.Requests;
using Branch.Application.Inventory.OpeningStock.Services;
using Branch.Application.Inventory.Stock.DTOs;
using Branch.Application.Inventory.Stock.Filters;
using Branch.Application.Inventory.Stock.ReadServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

namespace Branch.Api.Inventory.Controllers;

/// <summary>
/// نقاط API لمخزون الفرع الحالي، وإدخال الرصيد الافتتاحي، والنقل بين مواقع المستودع.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class StockController(
    IStockReadService reads, OpeningStockService openings, LocationTransferService transfers) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = BranchPermissions.Stock.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductStockResponse>>>> Search([FromQuery] StockFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{productId:guid}")]
    [Authorize(Policy = BranchPermissions.Stock.View)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BatchStockResponse>>>> GetBatches(Guid productId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetBatchesAsync(
            productId, User.GetPermissions().Contains(BranchPermissions.Stock.ViewCosts), cancellationToken));

    [HttpPost("opening")]
    [Authorize(Policy = BranchPermissions.Stock.EnterOpening)]
    public async Task<IActionResult> EnterOpeningStock(OpeningStockRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await openings.EnterOpeningStockAsync(request, cancellationToken));

    [HttpPost("location-transfers")]
    [Authorize(Policy = BranchPermissions.Stock.Transfer)]
    public async Task<IActionResult> Transfer(LocationTransferRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await transfers.TransferAsync(request, cancellationToken));
}
