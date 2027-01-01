using Central.Api.Security.Permissions;
using Central.Application.Sales.BranchCashierShifts.DTOs;
using Central.Application.Sales.BranchCashierShifts.Filters;
using Central.Application.Sales.BranchCashierShifts.ReadServices;
using Central.Application.Sales.BranchCashierShifts.Requests;
using Central.Application.Sales.BranchCashierShifts.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Sales.Controllers;

/// <summary>
/// نقاط API لمتابعة ورديات الفروع ومراجعة فروق نقدها.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class CashierShiftsController(CashDifferenceReviewService reviews, IBranchCashierShiftReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.CashierShifts.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchCashierShiftSummaryResponse>>>> Search([FromQuery] BranchCashierShiftFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{cashierShiftId:guid}")]
    [Authorize(Policy = CentralPermissions.CashierShifts.View)]
    public async Task<ActionResult<ApiResponse<BranchCashierShiftResponse>>> Get(Guid cashierShiftId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(cashierShiftId, cancellationToken));

    [HttpPost("{cashierShiftId:guid}/investigate-difference")]
    [Authorize(Policy = CentralPermissions.CashierShifts.ReviewDifferences)]
    public async Task<IActionResult> StartInvestigation(Guid cashierShiftId, CashReviewNoteRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await reviews.StartInvestigationAsync(cashierShiftId, request, cancellationToken));

    [HttpPost("{cashierShiftId:guid}/approve-difference")]
    [Authorize(Policy = CentralPermissions.CashierShifts.ReviewDifferences)]
    public async Task<IActionResult> ApproveDifference(Guid cashierShiftId, CashReviewNoteRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await reviews.ApproveDifferenceAsync(cashierShiftId, request, cancellationToken));
}
