using Central.Api.Security.Permissions;
using Central.Application.Sales.BranchSalesInvoices.DTOs;
using Central.Application.Sales.BranchSalesInvoices.Filters;
using Central.Application.Sales.BranchSalesInvoices.ReadServices;
using Central.Application.Sales.BranchSalesInvoices.Requests;
using Central.Application.Sales.BranchSalesInvoices.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

namespace Central.Api.Sales.Controllers;

/// <summary>
/// نقاط API لمتابعة فواتير الفروع والنظر في مشاكلها؛ الفاتورة لا تُعدَّل في المركز.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class SalesInvoicesController(InvoiceIssueService issues, IBranchSalesInvoiceReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.SalesInvoices.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchSalesInvoiceSummaryResponse>>>> Search([FromQuery] BranchSalesInvoiceFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{salesInvoiceId:guid}")]
    [Authorize(Policy = CentralPermissions.SalesInvoices.View)]
    public async Task<ActionResult<ApiResponse<BranchSalesInvoiceResponse>>> Get(Guid salesInvoiceId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(
            salesInvoiceId, User.GetPermissions().Contains(CentralPermissions.SalesInvoices.ViewCosts), cancellationToken));

    [HttpPost("{salesInvoiceId:guid}/resolve-issues")]
    [Authorize(Policy = CentralPermissions.SalesInvoices.ResolveIssues)]
    public async Task<IActionResult> ResolveIssues(Guid salesInvoiceId, InvoiceIssueResolutionRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await issues.ResolveIssuesAsync(salesInvoiceId, request, cancellationToken));
}
