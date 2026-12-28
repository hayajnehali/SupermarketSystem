using Central.Api.Security.Permissions;
using Central.Application.Organization.RegisteredDevices.DTOs;
using Central.Application.Organization.RegisteredDevices.Filters;
using Central.Application.Organization.RegisteredDevices.ReadServices;
using Central.Application.Organization.RegisteredDevices.Requests;
using Central.Application.Organization.RegisteredDevices.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API لتسجيل أجهزة الفروع وإصدار رموز تفعيلها وإيقافها من الإدارة المركزية.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class RegisteredDevicesController(
    RegisteredDeviceService devices, IRegisteredDeviceReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.RegisteredDevices.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<RegisteredDeviceResponse>>>> Search([FromQuery] RegisteredDeviceFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{deviceId:guid}")]
    [Authorize(Policy = CentralPermissions.RegisteredDevices.View)]
    public async Task<ActionResult<ApiResponse<RegisteredDeviceResponse>>> Get(Guid deviceId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(deviceId, cancellationToken));

    [HttpPost]
    [Authorize(Policy = CentralPermissions.RegisteredDevices.Manage)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<DeviceActivationCodeResponse>>> Register(RegisterDeviceRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await devices.RegisterAsync(request, cancellationToken), nameof(Get), x => new { deviceId = x.DeviceId });

    [HttpPost("{deviceId:guid}/activation-code")]
    [Authorize(Policy = CentralPermissions.RegisteredDevices.Manage)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<DeviceActivationCodeResponse>>> IssueActivationCode(Guid deviceId, CancellationToken cancellationToken)
        => this.ToOk(await devices.IssueActivationCodeAsync(deviceId, cancellationToken));

    [HttpPost("{deviceId:guid}/suspend")]
    [Authorize(Policy = CentralPermissions.RegisteredDevices.Manage)]
    public async Task<IActionResult> Suspend(Guid deviceId, CancellationToken cancellationToken)
        => this.ToNoContent(await devices.SuspendAsync(deviceId, cancellationToken));

    [HttpPost("{deviceId:guid}/reactivate")]
    [Authorize(Policy = CentralPermissions.RegisteredDevices.Manage)]
    public async Task<IActionResult> Reactivate(Guid deviceId, CancellationToken cancellationToken)
        => this.ToNoContent(await devices.ReactivateAsync(deviceId, cancellationToken));

    [HttpPost("{deviceId:guid}/revoke")]
    [Authorize(Policy = CentralPermissions.RegisteredDevices.Manage)]
    public async Task<IActionResult> Revoke(Guid deviceId, CancellationToken cancellationToken)
        => this.ToNoContent(await devices.RevokeAsync(deviceId, cancellationToken));
}
