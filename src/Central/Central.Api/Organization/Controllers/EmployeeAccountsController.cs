using Central.Api.Security.Authentication;
using Central.Application.Organization.EmployeeAccounts.Requests;
using Central.Application.Organization.EmployeeAccounts.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API لحساب الموظف المسجّل دخوله.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class EmployeeAccountsController(EmployeeAccountService accounts) : ControllerBase
{
    [HttpPut("current/password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await accounts.ChangePasswordAsync(User.GetSessionId(), request, cancellationToken));
}
