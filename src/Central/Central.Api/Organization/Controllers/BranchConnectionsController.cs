using Central.Api.Security.Permissions;
using Central.Application.Organization.BranchConnections.DTOs;
using Central.Application.Organization.BranchConnections.Filters;
using Central.Application.Organization.BranchConnections.ReadServices;
using Central.Application.Organization.BranchConnections.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API لمتابعة اتصال الفروع وإصدار مفاتيحها وإلغائها من الإدارة المركزية.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class BranchConnectionsController(
    BranchConnectionService connections, IBranchConnectionReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.BranchConnections.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchConnectionSummaryResponse>>>> Search([FromQuery] BranchConnectionFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{branchId:guid}")]
    [Authorize(Policy = CentralPermissions.BranchConnections.View)]
    public async Task<ActionResult<ApiResponse<BranchConnectionResponse>>> Get(Guid branchId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(branchId, cancellationToken));

    [HttpPost("{branchId:guid}/keys")]
    [Authorize(Policy = CentralPermissions.BranchConnections.Manage)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<IssuedBranchKeyResponse>>> IssueKey(Guid branchId, CancellationToken cancellationToken)
        => this.ToCreated(await connections.IssueKeyAsync(branchId, cancellationToken), nameof(Get), _ => new { branchId });

    [HttpPost("{branchId:guid}/keys/{keyId:guid}/revoke")]
    [Authorize(Policy = CentralPermissions.BranchConnections.Manage)]
    public async Task<IActionResult> RevokeKey(Guid branchId, Guid keyId, CancellationToken cancellationToken)
        => this.ToNoContent(await connections.RevokeKeyAsync(branchId, keyId, cancellationToken));
}
