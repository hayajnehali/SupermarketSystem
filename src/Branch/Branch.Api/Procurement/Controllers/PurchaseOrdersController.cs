using Branch.Api.Security.Permissions;
using Branch.Application.Procurement.BranchPurchaseOrders.DTOs;
using Branch.Application.Procurement.BranchPurchaseOrders.Filters;
using Branch.Application.Procurement.BranchPurchaseOrders.ReadServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

namespace Branch.Api.Procurement.Controllers;

/// <summary>
/// نقاط API لقراءة أوامر الشراء المعتمدة للفرع؛ لا يظهر السعر إلا لمن يملك صلاحيته.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class PurchaseOrdersController(IBranchPurchaseOrderReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = BranchPermissions.PurchaseOrders.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchPurchaseOrderSummaryResponse>>>> Search([FromQuery] BranchPurchaseOrderFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{purchaseOrderId:guid}")]
    [Authorize(Policy = BranchPermissions.PurchaseOrders.View)]
    public async Task<ActionResult<ApiResponse<BranchPurchaseOrderResponse>>> Get(Guid purchaseOrderId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(
            purchaseOrderId, User.GetPermissions().Contains(BranchPermissions.PurchaseOrders.ViewPrices), cancellationToken));
}
