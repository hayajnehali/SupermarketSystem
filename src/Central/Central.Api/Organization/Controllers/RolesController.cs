using Central.Api.Security.Permissions;
using Central.Application.Organization.Roles.DTOs;
using Central.Application.Organization.Roles.Filters;
using Central.Application.Organization.Roles.ReadServices;
using Central.Application.Organization.Roles.Requests;
using Central.Application.Organization.Roles.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API لقراءة الأدوار الأساسية وتغيير صلاحياتها.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class RolesController(RoleService roles, IRoleReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.Roles.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<RoleSummaryResponse>>>> Search([FromQuery] RoleFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{roleId:guid}")]
    [Authorize(Policy = CentralPermissions.Roles.View)]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> Get(Guid roleId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(roleId, cancellationToken));

    [HttpPut("{roleId:guid}/permissions")]
    [Authorize(Policy = CentralPermissions.Roles.Update)]
    public async Task<IActionResult> SetPermissions(Guid roleId, RolePermissionsRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await roles.SetPermissionsAsync(roleId, request, cancellationToken));
}
