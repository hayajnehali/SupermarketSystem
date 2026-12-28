using Central.Api.Security.Permissions;
using Central.Application.Organization.Employees.DTOs;
using Central.Application.Organization.Employees.Filters;
using Central.Application.Organization.Employees.ReadServices;
using Central.Application.Organization.Employees.Requests;
using Central.Application.Organization.Employees.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API لإدارة الموظفين وتعييناتهم ووصولهم وحالتهم من الإدارة المركزية.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class EmployeesController(
    EmployeeService employees,
    IEmployeeReadService reads,
    EmployeeStatusService status,
    EmployeeAccessService access) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.Employees.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<EmployeeSummaryResponse>>>> Search([FromQuery] EmployeeFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{employeeId:guid}")]
    [Authorize(Policy = CentralPermissions.Employees.View)]
    public async Task<ActionResult<ApiResponse<EmployeeResponse>>> Get(Guid employeeId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(employeeId, cancellationToken));

    /// <summary>The response shows the temporary password once, so no cache may keep it.</summary>
    [HttpPost]
    [Authorize(Policy = CentralPermissions.Employees.Create)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<ApiResponse<EmployeeAccountCreatedResponse>>> Create(CreateEmployeeRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await employees.CreateAsync(request, cancellationToken), nameof(Get), created => new { employeeId = created.Id });

    [HttpPut("{employeeId:guid}")]
    [Authorize(Policy = CentralPermissions.Employees.Update)]
    public async Task<IActionResult> Update(Guid employeeId, UpdateEmployeeRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await employees.UpdateAsync(employeeId, request, cancellationToken));

    [HttpPost("{employeeId:guid}/suspend")]
    [Authorize(Policy = CentralPermissions.Employees.Suspend)]
    public async Task<IActionResult> Suspend(Guid employeeId, CancellationToken cancellationToken)
        => this.ToNoContent(await status.SuspendAsync(employeeId, cancellationToken));

    [HttpPost("{employeeId:guid}/reactivate")]
    [Authorize(Policy = CentralPermissions.Employees.Suspend)]
    public async Task<IActionResult> Reactivate(Guid employeeId, CancellationToken cancellationToken)
        => this.ToNoContent(await status.ReactivateAsync(employeeId, cancellationToken));

    [HttpPost("{employeeId:guid}/end-employment")]
    [Authorize(Policy = CentralPermissions.Employees.EndEmployment)]
    public async Task<IActionResult> EndEmployment(Guid employeeId, EndEmploymentRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await status.EndEmploymentAsync(employeeId, request, cancellationToken));

    [HttpPost("{employeeId:guid}/assignments")]
    [Authorize(Policy = CentralPermissions.Employees.AssignBranches)]
    public async Task<IActionResult> AssignToBranch(Guid employeeId, BranchAssignmentRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await employees.AssignToBranchAsync(employeeId, request, cancellationToken));

    [HttpPost("{employeeId:guid}/assignments/{assignmentId:guid}/end")]
    [Authorize(Policy = CentralPermissions.Employees.AssignBranches)]
    public async Task<IActionResult> EndAssignment(
        Guid employeeId, Guid assignmentId, EndAssignmentRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await employees.EndAssignmentAsync(employeeId, assignmentId, request, cancellationToken));

    [HttpPost("{employeeId:guid}/assignments/{assignmentId:guid}/transfer")]
    [Authorize(Policy = CentralPermissions.Employees.AssignBranches)]
    public async Task<IActionResult> Transfer(
        Guid employeeId, Guid assignmentId, BranchAssignmentRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await employees.TransferAsync(employeeId, assignmentId, request, cancellationToken));

    [HttpPut("{employeeId:guid}/role")]
    [Authorize(Policy = CentralPermissions.Employees.ManageAccess)]
    public async Task<IActionResult> SetRole(Guid employeeId, EmployeeRoleRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await access.SetRoleAsync(employeeId, request, cancellationToken));

    [HttpPost("{employeeId:guid}/permission-decisions")]
    [Authorize(Policy = CentralPermissions.Employees.ManageAccess)]
    public async Task<IActionResult> DecidePermission(Guid employeeId, PermissionDecisionRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await access.DecidePermissionAsync(employeeId, request, cancellationToken));

    [HttpPost("{employeeId:guid}/permission-decisions/{decisionId:guid}/end")]
    [Authorize(Policy = CentralPermissions.Employees.ManageAccess)]
    public async Task<IActionResult> EndPermissionDecision(Guid employeeId, Guid decisionId, CancellationToken cancellationToken)
        => this.ToNoContent(await access.EndPermissionDecisionAsync(employeeId, decisionId, cancellationToken));

    /// <summary>The response shows the temporary password once, so no cache may keep it.</summary>
    [HttpPost("{employeeId:guid}/reset-password")]
    [Authorize(Policy = CentralPermissions.Employees.ResetPassword)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<ApiResponse<TemporaryPasswordResponse>>> ResetPassword(Guid employeeId, CancellationToken cancellationToken)
        => this.ToOk(await access.ResetPasswordAsync(employeeId, cancellationToken));

    [HttpPost("{employeeId:guid}/revoke-sessions")]
    [Authorize(Policy = CentralPermissions.EmployeeSessions.Revoke)]
    public async Task<IActionResult> RevokeSessions(Guid employeeId, CancellationToken cancellationToken)
        => this.ToNoContent(await access.RevokeSessionsAsync(employeeId, cancellationToken));
}
