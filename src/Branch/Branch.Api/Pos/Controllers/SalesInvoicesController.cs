using Branch.Api.Security.Permissions;
using Branch.Application.Pos.Sales.SalesInvoices.DTOs;
using Branch.Application.Pos.Sales.SalesInvoices.Filters;
using Branch.Application.Pos.Sales.SalesInvoices.ReadServices;
using Branch.Application.Pos.Sales.SalesInvoices.Requests;
using Branch.Application.Pos.Sales.SalesInvoices.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

namespace Branch.Api.Pos.Controllers;

/// <summary>
/// نقاط API للبيع نقداً وقراءة الفواتير؛ الفاتورة لا تُعدَّل ولا تُحذف.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class SalesInvoicesController(SalesInvoiceService sales, ISalesInvoiceReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = BranchPermissions.SalesInvoices.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<SalesInvoiceSummaryResponse>>>> Search([FromQuery] SalesInvoiceFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{salesInvoiceId:guid}")]
    [Authorize(Policy = BranchPermissions.SalesInvoices.View)]
    public async Task<ActionResult<ApiResponse<SalesInvoiceResponse>>> Get(Guid salesInvoiceId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(
            salesInvoiceId, User.GetPermissions().Contains(BranchPermissions.Stock.ViewCosts), cancellationToken));

    [HttpPost]
    [Authorize(Policy = BranchPermissions.SalesInvoices.Create)]
    public async Task<ActionResult<ApiResponse<CompletedSaleResponse>>> SellForCash(CashSaleRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await sales.CompleteCashSaleAsync(request, cancellationToken), nameof(Get), sale => new { salesInvoiceId = sale.SalesInvoiceId });
}
