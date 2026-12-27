using Central.Api.Security.Authentication;
using Central.Application.Organization.EmployeeSessions.DTOs;
using Central.Application.Organization.EmployeeSessions.Requests;
using Central.Application.Organization.EmployeeSessions.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API لدخول موظف المركز وخروجه وجلسته الحالية وفرعها الفعّال.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class EmployeeSessionsController(
    EmployeeSessionService sessions, EmployeeSessionReadService reads) : ControllerBase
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
        => this.ToOk(await reads.GetCurrentAsync(
            User.SessionId(),
            [.. User.FindAll(PermissionAuthorizationExtensions.PermissionClaim).Select(x => x.Value)],
            cancellationToken));

    [HttpDelete("current")]
    [Authorize]
    public async Task<IActionResult> SignOutCurrent(CancellationToken cancellationToken)
    {
        var result = await sessions.SignOutAsync(User.SessionId(), cancellationToken);
        if (result.IsSuccess)
            await HttpContext.EndSessionAsync();
        return this.ToNoContent(result);
    }

    [HttpPut("current/active-branch")]
    [Authorize]
    public async Task<IActionResult> ChangeActiveBranch(ActiveBranchRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await sessions.ChangeActiveBranchAsync(User.SessionId(), request, cancellationToken));
}
