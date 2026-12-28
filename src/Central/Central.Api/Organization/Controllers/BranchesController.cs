using Central.Api.Security.Permissions;
using Central.Application.Organization.Branches.DTOs;
using Central.Application.Organization.Branches.Filters;
using Central.Application.Organization.Branches.ReadServices;
using Central.Application.Organization.Branches.Requests;
using Central.Application.Organization.Branches.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API لإدارة الفروع من الإدارة المركزية.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class BranchesController(BranchService branches, IBranchReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.Branches.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchResponse>>>> Search([FromQuery] BranchFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{branchId:guid}")]
    [Authorize(Policy = CentralPermissions.Branches.View)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> Get(Guid branchId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(branchId, cancellationToken));

    [HttpPost]
    [Authorize(Policy = CentralPermissions.Branches.Create)]
    public async Task<IActionResult> Create(CreateBranchRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await branches.CreateAsync(request, cancellationToken), nameof(Get), branchId => new { branchId });

    [HttpPut("{branchId:guid}")]
    [Authorize(Policy = CentralPermissions.Branches.Update)]
    public async Task<IActionResult> Update(Guid branchId, UpdateBranchRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await branches.UpdateAsync(branchId, request, cancellationToken));

    [HttpPost("{branchId:guid}/suspend")]
    [Authorize(Policy = CentralPermissions.Branches.Suspend)]
    public async Task<IActionResult> Suspend(Guid branchId, CancellationToken cancellationToken)
        => this.ToNoContent(await branches.SuspendAsync(branchId, cancellationToken));

    [HttpPost("{branchId:guid}/reactivate")]
    [Authorize(Policy = CentralPermissions.Branches.Suspend)]
    public async Task<IActionResult> Reactivate(Guid branchId, CancellationToken cancellationToken)
        => this.ToNoContent(await branches.ReactivateAsync(branchId, cancellationToken));
}
