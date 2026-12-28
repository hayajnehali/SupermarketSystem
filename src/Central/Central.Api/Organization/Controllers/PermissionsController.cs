using Central.Api.Security.Permissions;
using Central.Application.Organization.Permissions.DTOs;
using Central.Application.Organization.Permissions.Filters;
using Central.Application.Organization.Permissions.ReadServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API لقراءة الصلاحيات المعرّفة في النظام.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class PermissionsController(IPermissionReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.Roles.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<PermissionResponse>>>> Search([FromQuery] PermissionFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));
}
