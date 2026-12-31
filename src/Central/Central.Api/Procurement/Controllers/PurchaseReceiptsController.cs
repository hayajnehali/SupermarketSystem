using Central.Api.Security.Permissions;
using Central.Application.Procurement.BranchPurchaseReceipts.DTOs;
using Central.Application.Procurement.BranchPurchaseReceipts.Filters;
using Central.Application.Procurement.BranchPurchaseReceipts.ReadServices;
using Central.Application.Procurement.BranchPurchaseReceipts.Requests;
using Central.Application.Procurement.BranchPurchaseReceipts.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Procurement.Controllers;

/// <summary>
/// نقاط API لمتابعة استلامات الفروع والقرار في كمياتها الزائدة.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class PurchaseReceiptsController(ExcessDecisionService decisions, IBranchPurchaseReceiptReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.PurchaseReceipts.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchPurchaseReceiptSummaryResponse>>>> Search([FromQuery] BranchPurchaseReceiptFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{purchaseReceiptId:guid}")]
    [Authorize(Policy = CentralPermissions.PurchaseReceipts.View)]
    public async Task<ActionResult<ApiResponse<BranchPurchaseReceiptResponse>>> Get(Guid purchaseReceiptId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(purchaseReceiptId, cancellationToken));

    [HttpPost("{purchaseReceiptId:guid}/excess-decision")]
    [Authorize(Policy = CentralPermissions.PurchaseReceipts.DecideExcess)]
    public async Task<IActionResult> DecideExcess(Guid purchaseReceiptId, ExcessDecisionRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await decisions.DecideExcessAsync(purchaseReceiptId, request, cancellationToken));
}
