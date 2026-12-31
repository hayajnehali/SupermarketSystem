using Central.Api.Security.Authentication;
using Central.Api.Security.Permissions;
using Central.Application.Organization.EmployeeSessions.DTOs;
using Central.Application.Organization.EmployeeSessions.Filters;
using Central.Application.Organization.EmployeeSessions.ReadServices;
using Central.Application.Organization.EmployeeSessions.Requests;
using Central.Application.Organization.EmployeeSessions.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API لدخول موظف المركز وخروجه وجلسته الحالية، ولإدارة جلسات الموظفين.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class EmployeeSessionsController(
    EmployeeSessionService sessions, IEmployeeSessionReadService reads) : ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(SignInRateLimit.Policy)]
    public async Task<IActionResult> SignIn(SignInRequest request, CancellationToken cancellationToken)
    {
        var result = await sessions.SignInAsync(request, cancellationToken);
        if (result.IsSuccess)
            await HttpContext.StartSessionAsync(result.Data);
        return this.ToNoContent(result);
    }

    [HttpGet("current")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<EmployeeSessionResponse>>> GetCurrent(CancellationToken cancellationToken)
        => this.ToOk(await reads.GetCurrentAsync(User.GetSessionId(), User.GetEffectiveAccess(), cancellationToken));

    [HttpDelete("current")]
    [Authorize]
    public async Task<IActionResult> SignOutCurrent(CancellationToken cancellationToken)
    {
        var result = await sessions.SignOutAsync(User.GetSessionId(), cancellationToken);
        if (result.IsSuccess)
            await HttpContext.EndSessionAsync();
        return this.ToNoContent(result);
    }

    [HttpPut("current/active-branch")]
    [Authorize(Policy = SessionAuthentication.OwnPasswordPolicy)]
    public async Task<IActionResult> ChangeActiveBranch(ActiveBranchRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await sessions.ChangeActiveBranchAsync(User.GetSessionId(), request, cancellationToken));

    [HttpGet]
    [Authorize(Policy = CentralPermissions.EmployeeSessions.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<EmployeeSessionSummaryResponse>>>> Search([FromQuery] EmployeeSessionFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpPost("{sessionId:guid}/revoke")]
    [Authorize(Policy = CentralPermissions.EmployeeSessions.Revoke)]
    public async Task<IActionResult> Revoke(Guid sessionId, CancellationToken cancellationToken)
        => this.ToNoContent(await sessions.RevokeAsync(sessionId, cancellationToken));
}
