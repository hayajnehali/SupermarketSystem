using Central.Api.Security.Permissions;
using Central.Application.Procurement.Suppliers.DTOs;
using Central.Application.Procurement.Suppliers.Filters;
using Central.Application.Procurement.Suppliers.ReadServices;
using Central.Application.Procurement.Suppliers.Requests;
using Central.Application.Procurement.Suppliers.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Procurement.Controllers;

/// <summary>
/// نقاط API لإدارة الموردين واعتمادهم وجهات اتصالهم وأسعارهم ورموز منتجاتهم وشروط الإرجاع من الإدارة المركزية.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class SuppliersController(
    SupplierService suppliers, SupplierProductService supplierProducts, ISupplierReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.Suppliers.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<SupplierSummaryResponse>>>> Search([FromQuery] SupplierFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{supplierId:guid}")]
    [Authorize(Policy = CentralPermissions.Suppliers.View)]
    public async Task<ActionResult<ApiResponse<SupplierResponse>>> Get(Guid supplierId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(supplierId, cancellationToken));

    [HttpGet("prices")]
    [Authorize(Policy = CentralPermissions.Suppliers.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<SupplierProductPriceResponse>>>> SearchPrices([FromQuery] SupplierProductPriceFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchPricesAsync(filter, cancellationToken));

    [HttpGet("product-identifiers")]
    [Authorize(Policy = CentralPermissions.Suppliers.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<SupplierProductIdentifierResponse>>>> SearchIdentifiers([FromQuery] SupplierProductIdentifierFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchIdentifiersAsync(filter, cancellationToken));

    [HttpPost]
    [Authorize(Policy = CentralPermissions.Suppliers.Create)]
    public async Task<IActionResult> Create(CreateSupplierRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await suppliers.CreateAsync(request, cancellationToken), nameof(Get), supplierId => new { supplierId });

    [HttpPut("{supplierId:guid}")]
    [Authorize(Policy = CentralPermissions.Suppliers.Update)]
    public async Task<IActionResult> Update(Guid supplierId, UpdateSupplierRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await suppliers.UpdateAsync(supplierId, request, cancellationToken));

    [HttpPost("{supplierId:guid}/approve")]
    [Authorize(Policy = CentralPermissions.Suppliers.Approve)]
    public async Task<IActionResult> Approve(Guid supplierId, CancellationToken cancellationToken)
        => this.ToNoContent(await suppliers.ApproveAsync(supplierId, cancellationToken));

    [HttpPost("{supplierId:guid}/suspend")]
    [Authorize(Policy = CentralPermissions.Suppliers.Suspend)]
    public async Task<IActionResult> Suspend(Guid supplierId, SupplierSuspensionRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await suppliers.SuspendAsync(supplierId, request, cancellationToken));

    [HttpPost("{supplierId:guid}/reactivate")]
    [Authorize(Policy = CentralPermissions.Suppliers.Suspend)]
    public async Task<IActionResult> Reactivate(Guid supplierId, CancellationToken cancellationToken)
        => this.ToNoContent(await suppliers.ReactivateAsync(supplierId, cancellationToken));

    [HttpPost("{supplierId:guid}/contacts")]
    [Authorize(Policy = CentralPermissions.Suppliers.Update)]
    public async Task<IActionResult> AddContact(Guid supplierId, SupplierContactRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await suppliers.AddContactAsync(supplierId, request, cancellationToken));

    [HttpPost("{supplierId:guid}/contacts/{contactId:guid}/make-primary")]
    [Authorize(Policy = CentralPermissions.Suppliers.Update)]
    public async Task<IActionResult> SetPrimaryContact(Guid supplierId, Guid contactId, CancellationToken cancellationToken)
        => this.ToNoContent(await suppliers.SetPrimaryContactAsync(supplierId, contactId, cancellationToken));

    [HttpPost("{supplierId:guid}/contacts/{contactId:guid}/deactivate")]
    [Authorize(Policy = CentralPermissions.Suppliers.Update)]
    public async Task<IActionResult> DeactivateContact(Guid supplierId, Guid contactId, CancellationToken cancellationToken)
        => this.ToNoContent(await suppliers.DeactivateContactAsync(supplierId, contactId, cancellationToken));

    [HttpPost("{supplierId:guid}/return-terms")]
    [Authorize(Policy = CentralPermissions.Suppliers.Update)]
    public async Task<IActionResult> AddReturnTerms(Guid supplierId, SupplierReturnTermsRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await suppliers.AddReturnTermsAsync(supplierId, request, cancellationToken));

    [HttpPost("{supplierId:guid}/products/{productId:guid}/prices")]
    [Authorize(Policy = CentralPermissions.Suppliers.ManagePrices)]
    public async Task<IActionResult> AddPrice(
        Guid supplierId, Guid productId, SupplierProductPriceRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await supplierProducts.AddPriceAsync(supplierId, productId, request, cancellationToken));

    [HttpPost("{supplierId:guid}/products/{productId:guid}/prices/{priceId:guid}/end")]
    [Authorize(Policy = CentralPermissions.Suppliers.ManagePrices)]
    public async Task<IActionResult> EndPrice(
        Guid supplierId, Guid productId, Guid priceId, EndSupplierProductPriceRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await supplierProducts.EndPriceAsync(supplierId, productId, priceId, request, cancellationToken));

    [HttpPost("{supplierId:guid}/products/{productId:guid}/prices/{priceId:guid}/deactivate")]
    [Authorize(Policy = CentralPermissions.Suppliers.ManagePrices)]
    public async Task<IActionResult> DeactivatePrice(
        Guid supplierId, Guid productId, Guid priceId, CancellationToken cancellationToken)
        => this.ToNoContent(await supplierProducts.DeactivatePriceAsync(supplierId, productId, priceId, cancellationToken));

    [HttpPost("{supplierId:guid}/products/{productId:guid}/identifiers")]
    [Authorize(Policy = CentralPermissions.Suppliers.Update)]
    public async Task<IActionResult> AddIdentifier(
        Guid supplierId, Guid productId, SupplierProductIdentifierRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await supplierProducts.AddIdentifierAsync(supplierId, productId, request, cancellationToken));

    [HttpPost("{supplierId:guid}/products/{productId:guid}/identifiers/{identifierId:guid}/deactivate")]
    [Authorize(Policy = CentralPermissions.Suppliers.Update)]
    public async Task<IActionResult> DeactivateIdentifier(
        Guid supplierId, Guid productId, Guid identifierId, CancellationToken cancellationToken)
        => this.ToNoContent(await supplierProducts.DeactivateIdentifierAsync(supplierId, productId, identifierId, cancellationToken));
}
