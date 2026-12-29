using Central.Api.Security.Authentication;
using Central.Application.Organization.BranchAccess.Services;
using Central.Application.Organization.RegisteredDevices.Services;
using Central.Application.Procurement.PurchaseOrders.ReadServices;
using Central.Application.ProductCatalog.Products.ReadServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.Contracts.Api;
using Supermarket.Contracts.Integration.BranchAccess;
using Supermarket.Contracts.Integration.BranchReferenceData;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Organization.Controllers;

/// <summary>
/// نقاط API التي يستدعيها الفرع نفسه بمفتاحه؛ الفرع يُعرف من المفتاح ولا يُقبل من الطلب.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class BranchSynchronizationController(
    BranchAccessService access, RegisteredDeviceService devices, BranchSignInService signIns,
    IProductChangeReadService products, IPurchaseOrderChangeReadService orders, ICurrentActor actor) : ControllerBase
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

    [HttpPost(BranchSynchronizationApi.ProductChanges)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<ChangesResponse<ProductContent>>>> GetProductChanges(ChangesRequest request, CancellationToken cancellationToken)
        => this.ToOk(await products.GetChangesAsync(actor.RequireBranchId(), request, cancellationToken));

    [HttpPost(BranchSynchronizationApi.PurchaseOrderChanges)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<ChangesResponse<PurchaseOrderContent>>>> GetPurchaseOrderChanges(ChangesRequest request, CancellationToken cancellationToken)
        => this.ToOk(await orders.GetChangesAsync(actor.RequireBranchId(), request, cancellationToken));
}
