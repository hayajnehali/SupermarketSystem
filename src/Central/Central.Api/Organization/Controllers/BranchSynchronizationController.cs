using Central.Api.Security.Authentication;
using Central.Application.Organization.BranchAccess.Services;
using Central.Application.Organization.RegisteredDevices.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Supermarket.Contracts.Api;
using Supermarket.Contracts.Integration.BranchAccess;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API التي يستدعيها الفرع نفسه بمفتاحه؛ الفرع يُعرف من المفتاح ولا يُقبل من الطلب.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class BranchSynchronizationController(
    BranchAccessService access, RegisteredDeviceService devices, BranchSignInService signIns) : ControllerBase
{
    [HttpPost(BranchSynchronizationApi.AccessSnapshot)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<BranchAccessSnapshotResponse>>> GetAccessSnapshot(BranchAccessSnapshotRequest request, CancellationToken cancellationToken)
        => this.ToOk(await access.PublishAsync(request, cancellationToken));

    [HttpPost(BranchSynchronizationApi.DeviceActivations)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<DeviceActivationResponse>>> ActivateDevice(DeviceActivationRequest request, CancellationToken cancellationToken)
        => this.ToOk(await devices.ActivateAsync(request, cancellationToken));

    [HttpPost(BranchSynchronizationApi.EmployeeVerifications)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [EnableRateLimiting(SignInRateLimit.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<EmployeeVerificationResponse>>> VerifyEmployee(EmployeeVerificationRequest request, CancellationToken cancellationToken)
        => this.ToOk(await signIns.VerifyAsync(request, cancellationToken));
}
