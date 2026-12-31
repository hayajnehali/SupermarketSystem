using Branch.Api.Security;
using Branch.Application.Organization.EmployeeSessions.DTOs;
using Branch.Application.Organization.EmployeeSessions.ReadServices;
using Branch.Application.Organization.EmployeeSessions.Requests;
using Branch.Application.Organization.EmployeeSessions.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

namespace Branch.Api.Organization.Controllers;

/// <summary>
/// نقاط API لدخول الموظف في الفرع من جهاز مفعّل، وجلسته الحالية، وخروجه.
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
        var result = await sessions.SignInAsync(request, Request.GetDeviceCredential(), cancellationToken);
        if (result.IsSuccess)
            await HttpContext.StartSessionAsync(result.Data);
        return this.ToNoContent(result);
    }

    [HttpGet("current")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<EmployeeSessionResponse>>> GetCurrent(CancellationToken cancellationToken)
        => this.ToOk(await reads.GetCurrentAsync(User.GetSessionId(), User.GetPermissions(), cancellationToken));

    [HttpDelete("current")]
    [Authorize]
    public async Task<IActionResult> SignOutCurrent(CancellationToken cancellationToken)
    {
        var result = await sessions.SignOutAsync(User.GetSessionId(), cancellationToken);
        if (result.IsSuccess)
            await HttpContext.EndSessionAsync();
        return this.ToNoContent(result);
    }
}
