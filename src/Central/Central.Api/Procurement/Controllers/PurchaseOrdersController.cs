using Central.Api.Security.Permissions;
using Central.Application.Procurement.PurchaseOrders.DTOs;
using Central.Application.Procurement.PurchaseOrders.Filters;
using Central.Application.Procurement.PurchaseOrders.ReadServices;
using Central.Application.Procurement.PurchaseOrders.Requests;
using Central.Application.Procurement.PurchaseOrders.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Procurement.Controllers;

/// <summary>
/// نقاط API لإنشاء أوامر الشراء وتعديلها واعتمادها وإلغائها من الإدارة المركزية.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class PurchaseOrdersController(PurchaseOrderService orders, IPurchaseOrderReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.PurchaseOrders.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<PurchaseOrderSummaryResponse>>>> Search([FromQuery] PurchaseOrderFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{purchaseOrderId:guid}")]
    [Authorize(Policy = CentralPermissions.PurchaseOrders.View)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderResponse>>> Get(Guid purchaseOrderId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(purchaseOrderId, cancellationToken));

    [HttpGet("{purchaseOrderId:guid}/revisions/{revisionNumber:int}")]
    [Authorize(Policy = CentralPermissions.PurchaseOrders.View)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderRevisionResponse>>> GetRevision(
        Guid purchaseOrderId, int revisionNumber, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetRevisionAsync(purchaseOrderId, revisionNumber, cancellationToken));

    [HttpPost]
    [Authorize(Policy = CentralPermissions.PurchaseOrders.Create)]
    public async Task<IActionResult> Create(CreatePurchaseOrderRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await orders.CreateAsync(request, cancellationToken), nameof(Get), purchaseOrderId => new { purchaseOrderId });

    [HttpPut("{purchaseOrderId:guid}")]
    [Authorize(Policy = CentralPermissions.PurchaseOrders.Create)]
    public async Task<IActionResult> Update(Guid purchaseOrderId, UpdatePurchaseOrderRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await orders.UpdateAsync(purchaseOrderId, request, cancellationToken));

    [HttpPost("{purchaseOrderId:guid}/approve")]
    [Authorize(Policy = CentralPermissions.PurchaseOrders.Approve)]
    public async Task<IActionResult> Approve(Guid purchaseOrderId, CancellationToken cancellationToken)
        => this.ToNoContent(await orders.ApproveAsync(purchaseOrderId, cancellationToken));

    [HttpPost("{purchaseOrderId:guid}/amend")]
    [Authorize(Policy = CentralPermissions.PurchaseOrders.Approve)]
    public async Task<IActionResult> Amend(Guid purchaseOrderId, PurchaseOrderAmendmentRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await orders.AmendAsync(purchaseOrderId, request, cancellationToken));

    [HttpPost("{purchaseOrderId:guid}/cancel")]
    [Authorize(Policy = CentralPermissions.PurchaseOrders.Cancel)]
    public async Task<IActionResult> Cancel(Guid purchaseOrderId, PurchaseOrderCancellationRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await orders.CancelAsync(purchaseOrderId, request, cancellationToken));
}
