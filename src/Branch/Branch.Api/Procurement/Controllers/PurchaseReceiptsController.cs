using Branch.Api.Security.Permissions;
using Branch.Application.Procurement.PurchaseReceipts.DTOs;
using Branch.Application.Procurement.PurchaseReceipts.Filters;
using Branch.Application.Procurement.PurchaseReceipts.ReadServices;
using Branch.Application.Procurement.PurchaseReceipts.Requests;
using Branch.Application.Procurement.PurchaseReceipts.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

namespace Branch.Api.Procurement.Controllers;

/// <summary>
/// نقاط API لاستلام البضاعة مقابل أوامر الشراء، وإعادة الزيادة المرفوضة إلى المورد.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class PurchaseReceiptsController(PurchaseReceiptService receipts, IPurchaseReceiptReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = BranchPermissions.PurchaseReceipts.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<PurchaseReceiptSummaryResponse>>>> Search([FromQuery] PurchaseReceiptFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{purchaseReceiptId:guid}")]
    [Authorize(Policy = BranchPermissions.PurchaseReceipts.View)]
    public async Task<ActionResult<ApiResponse<PurchaseReceiptResponse>>> Get(Guid purchaseReceiptId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(
            purchaseReceiptId, User.GetPermissions().Contains(BranchPermissions.Stock.ViewCosts), cancellationToken));

    [HttpPost]
    [Authorize(Policy = BranchPermissions.PurchaseReceipts.Create)]
    public async Task<IActionResult> ReceiveGoods(PurchaseReceiptRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await receipts.ReceiveGoodsAsync(request, cancellationToken), nameof(Get), purchaseReceiptId => new { purchaseReceiptId });

    [HttpPost("{purchaseReceiptId:guid}/return-excess")]
    [Authorize(Policy = BranchPermissions.PurchaseReceipts.ReturnExcess)]
    public async Task<IActionResult> ReturnRefusedExcess(Guid purchaseReceiptId, CancellationToken cancellationToken)
        => this.ToNoContent(await receipts.ReturnRefusedExcessAsync(purchaseReceiptId, cancellationToken));
}
