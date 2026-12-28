using Branch.Api.Organization.DTOs;
using Branch.Api.Security;
using Branch.Application.Organization.Devices.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Api;
using Supermarket.Contracts.Integration.BranchAccess;
using Supermarket.Infrastructure.Shared.Api;

namespace Branch.Api.Organization.Controllers;

/// <summary>
/// نقطة API لتفعيل الجهاز الحالي في الفرع برمز من المركز.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class DevicesController(DeviceActivationService devices) : ControllerBase
{
    /// <summary>Anonymous on purpose: nobody can sign in before the device is active, and the code proves the approval.</summary>
    [HttpPost("activate")]
    [AllowAnonymous]
    [EnableRateLimiting(DeviceActivationRateLimit.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<ActivatedDeviceResponse>>> Activate(DeviceActivationRequest request, CancellationToken cancellationToken)
    {
        var activated = await devices.ActivateAsync(request, cancellationToken);
        if (!activated.IsSuccess)
            return this.ToOk(Result<ActivatedDeviceResponse>.Failure(activated.Errors));

        Response.SetDeviceCredential(activated.Data.Credential);
        return this.ToOk(Result<ActivatedDeviceResponse>.Success(
            new ActivatedDeviceResponse(activated.Data.DeviceId, activated.Data.DeviceCode)));
    }
}
