using Central.Api.Security.Authentication;
using Central.Application.Organization.BranchAccess.Services;
using Central.Application.Organization.RegisteredDevices.Services;
using Central.Application.Pricing.PriceVersions.ReadServices;
using Central.Application.Procurement.BranchPurchaseReceipts.ReadServices;
using Central.Application.Procurement.BranchPurchaseReceipts.Services;
using Central.Application.Procurement.PurchaseOrders.ReadServices;
using Central.Application.ProductCatalog.Products.ReadServices;
using Central.Application.Sales.BranchCashierShifts.Services;
using Central.Application.Sales.BranchSalesInvoices.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.Contracts.Api;
using Supermarket.Contracts.Integration.BranchAccess;
using Supermarket.Contracts.Integration.BranchOperations;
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
    IProductChangeReadService products, IPriceVersionChangeReadService prices, IPurchaseOrderChangeReadService orders,
    BranchPurchaseReceiptUploadService receipts, IBranchPurchaseReceiptReadService receiptReads,
    BranchSalesInvoiceUploadService invoices, BranchCashierShiftUploadService shifts, ICurrentActor actor) : ControllerBase
{
    [HttpPost(CentralEndpointsForBranch.GetEmployeesAndPermissions)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<BranchAccessSnapshotResponse>>> GetAccessSnapshot(BranchAccessSnapshotRequest request, CancellationToken cancellationToken)
        => this.ToOk(await access.PublishAccessSnapshotAsync(request, cancellationToken));

    [HttpPost(CentralEndpointsForBranch.ActivateDevice)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<DeviceActivationResponse>>> ActivateDevice(DeviceActivationRequest request, CancellationToken cancellationToken)
        => this.ToOk(await devices.ActivateAsync(request, cancellationToken));

    [HttpPost(CentralEndpointsForBranch.VerifyEmployeePassword)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [EnableRateLimiting(SignInRateLimit.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<EmployeeVerificationResponse>>> VerifyEmployee(EmployeeVerificationRequest request, CancellationToken cancellationToken)
        => this.ToOk(await signIns.VerifyEmployeeAsync(request, cancellationToken));

    [HttpPost(CentralEndpointsForBranch.GetChangedProducts)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<ChangesResponse<ProductContent>>>> GetProductChanges(ChangesRequest request, CancellationToken cancellationToken)
        => this.ToOk(await products.GetChangedProductsAsync(actor.RequireBranchId(), request, cancellationToken));

    [HttpPost(CentralEndpointsForBranch.GetPublishedPrices)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<ChangesResponse<PriceVersionContent>>>> GetPublishedPrices(ChangesRequest request, CancellationToken cancellationToken)
        => this.ToOk(await prices.GetPublishedPriceVersionsAsync(actor.RequireBranchId(), request, cancellationToken));

    [HttpPost(CentralEndpointsForBranch.GetChangedPurchaseOrders)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<ChangesResponse<PurchaseOrderContent>>>> GetPurchaseOrderChanges(ChangesRequest request, CancellationToken cancellationToken)
        => this.ToOk(await orders.GetChangedPurchaseOrdersAsync(actor.RequireBranchId(), request, cancellationToken));

    [HttpPost(CentralEndpointsForBranch.SendPurchaseReceipts)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<UploadResponse>>> StorePurchaseReceipts(UploadRequest<PurchaseReceiptContent> request, CancellationToken cancellationToken)
        => this.ToOk(await receipts.StoreReceiptsAsync(request, cancellationToken));

    [HttpPost(CentralEndpointsForBranch.GetExcessQuantityDecisions)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<ChangesResponse<PurchaseReceiptDecisionContent>>>> GetPurchaseReceiptDecisionChanges(ChangesRequest request, CancellationToken cancellationToken)
        => this.ToOk(await receiptReads.GetDecisionChangesAsync(actor.RequireBranchId(), request, cancellationToken));

    [HttpPost(CentralEndpointsForBranch.SendSalesInvoices)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<UploadResponse>>> StoreSalesInvoices(UploadRequest<SalesInvoiceContent> request, CancellationToken cancellationToken)
        => this.ToOk(await invoices.StoreInvoicesAsync(request, cancellationToken));

    [HttpPost(CentralEndpointsForBranch.SendCashierShifts)]
    [Authorize(Policy = BranchKeyAuthentication.Policy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ApiResponse<UploadResponse>>> StoreCashierShifts(UploadRequest<CashierShiftContent> request, CancellationToken cancellationToken)
        => this.ToOk(await shifts.StoreShiftsAsync(request, cancellationToken));
}
