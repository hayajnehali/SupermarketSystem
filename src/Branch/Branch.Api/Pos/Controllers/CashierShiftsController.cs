using Branch.Api.Security.Permissions;
using Branch.Application.Pos.Shifts.CashierShifts.DTOs;
using Branch.Application.Pos.Shifts.CashierShifts.Filters;
using Branch.Application.Pos.Shifts.CashierShifts.ReadServices;
using Branch.Application.Pos.Shifts.CashierShifts.Requests;
using Branch.Application.Pos.Shifts.CashierShifts.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Branch.Api.Pos.Controllers;

/// <summary>
/// نقاط API لوردية الكاشير: فتحها وعدّ نقدها وإغلاقها، والنقد الداخل والخارج.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class CashierShiftsController(CashierShiftService shifts, ICashierShiftReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = BranchPermissions.CashierShifts.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<CashierShiftResponse>>>> Search([FromQuery] CashierShiftFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{cashierShiftId:guid}")]
    [Authorize(Policy = BranchPermissions.CashierShifts.View)]
    public async Task<ActionResult<ApiResponse<CashierShiftDetailsResponse>>> Get(Guid cashierShiftId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(cashierShiftId, cancellationToken));

    [HttpGet("current")]
    [Authorize(Policy = BranchPermissions.CashierShifts.Work)]
    public async Task<ActionResult<ApiResponse<CashierShiftResponse>>> GetOwn(CancellationToken cancellationToken)
        => this.ToOk(await reads.GetOwnUnclosedAsync(cancellationToken));

    [HttpPost]
    [Authorize(Policy = BranchPermissions.CashierShifts.Work)]
    public async Task<IActionResult> Open(OpenShiftRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await shifts.OpenShiftAsync(request, cancellationToken), nameof(Get), cashierShiftId => new { cashierShiftId });

    [HttpPost("current/cash-count")]
    [Authorize(Policy = BranchPermissions.CashierShifts.Work)]
    public async Task<ActionResult<ApiResponse<CashCountResponse>>> CountOwnCash(CashCountRequest request, CancellationToken cancellationToken)
        => this.ToOk(await shifts.CountOwnCashAsync(request, cancellationToken));

    [HttpPost("current/cash-difference-reason")]
    [Authorize(Policy = BranchPermissions.CashierShifts.Work)]
    public async Task<IActionResult> ExplainOwnCashDifference(CashDifferenceReasonRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await shifts.ExplainOwnCashDifferenceAsync(request, cancellationToken));

    [HttpPost("{cashierShiftId:guid}/cash-count")]
    [Authorize(Policy = BranchPermissions.CashierShifts.CloseForOthers)]
    public async Task<ActionResult<ApiResponse<CashCountResponse>>> CountCash(Guid cashierShiftId, CashCountRequest request, CancellationToken cancellationToken)
        => this.ToOk(await shifts.CountCashOfShiftAsync(cashierShiftId, request, cancellationToken));

    [HttpPost("{cashierShiftId:guid}/cash-difference-reason")]
    [Authorize(Policy = BranchPermissions.CashierShifts.CloseForOthers)]
    public async Task<IActionResult> ExplainCashDifference(Guid cashierShiftId, CashDifferenceReasonRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await shifts.ExplainCashDifferenceOfShiftAsync(cashierShiftId, request, cancellationToken));

    [HttpPost("{cashierShiftId:guid}/cash-movements")]
    [Authorize(Policy = BranchPermissions.CashierShifts.MoveCash)]
    public async Task<IActionResult> MoveCash(Guid cashierShiftId, CashMovementRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await shifts.MoveCashAsync(cashierShiftId, request, cancellationToken));
}
