using System.ComponentModel.DataAnnotations;
using Central.Api.Security.Permissions;
using Central.Application.ProductCatalog.Products.DTOs;
using Central.Application.ProductCatalog.Products.Filters;
using Central.Application.ProductCatalog.Products.ReadServices;
using Central.Application.ProductCatalog.Products.Requests;
using Central.Application.ProductCatalog.Products.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.ProductCatalog.Controllers;

/// <summary>
/// نقاط API لإدارة المنتجات ووحداتها وباركوداتها وتحويلاتها ومكوناتها من الإدارة المركزية.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController(ProductService products, IProductReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.Products.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductSummaryResponse>>>> Search([FromQuery] ProductFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{productId:guid}")]
    [Authorize(Policy = CentralPermissions.Products.View)]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> Get(Guid productId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(productId, cancellationToken));

    [HttpGet("by-barcode/{barcode}")]
    [Authorize(Policy = CentralPermissions.Products.View)]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> GetByBarcode(
        [Required(ErrorMessage = ValidationMessageKeys.Required)] string barcode, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetByBarcodeAsync(barcode, cancellationToken));

    [HttpPost]
    [Authorize(Policy = CentralPermissions.Products.Create)]
    public async Task<IActionResult> Create(CreateProductRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await products.CreateAsync(request, cancellationToken), nameof(Get), productId => new { productId });

    [HttpPut("{productId:guid}")]
    [Authorize(Policy = CentralPermissions.Products.Update)]
    public async Task<IActionResult> Update(Guid productId, UpdateProductRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await products.UpdateAsync(productId, request, cancellationToken));

    [HttpPost("{productId:guid}/activate")]
    [Authorize(Policy = CentralPermissions.Products.Update)]
    public async Task<IActionResult> Activate(Guid productId, CancellationToken cancellationToken)
        => this.ToNoContent(await products.ActivateAsync(productId, cancellationToken));

    [HttpPost("{productId:guid}/deactivate")]
    [Authorize(Policy = CentralPermissions.Products.Deactivate)]
    public async Task<IActionResult> Deactivate(Guid productId, CancellationToken cancellationToken)
        => this.ToNoContent(await products.DeactivateAsync(productId, cancellationToken));

    [HttpPost("{productId:guid}/units")]
    [Authorize(Policy = CentralPermissions.Products.Update)]
    public async Task<IActionResult> AddUnit(Guid productId, ProductUnitRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await products.AddUnitAsync(productId, request, cancellationToken));

    [HttpPost("{productId:guid}/units/{unitId:guid}/deactivate")]
    [Authorize(Policy = CentralPermissions.Products.Update)]
    public async Task<IActionResult> DeactivateUnit(Guid productId, Guid unitId, CancellationToken cancellationToken)
        => this.ToNoContent(await products.DeactivateUnitAsync(productId, unitId, cancellationToken));

    [HttpPost("{productId:guid}/barcodes")]
    [Authorize(Policy = CentralPermissions.Products.Update)]
    public async Task<IActionResult> AddBarcode(Guid productId, ProductBarcodeRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await products.AddBarcodeAsync(productId, request, cancellationToken));

    [HttpPost("{productId:guid}/barcodes/{barcodeId:guid}/deactivate")]
    [Authorize(Policy = CentralPermissions.Products.Update)]
    public async Task<IActionResult> DeactivateBarcode(Guid productId, Guid barcodeId, CancellationToken cancellationToken)
        => this.ToNoContent(await products.DeactivateBarcodeAsync(productId, barcodeId, cancellationToken));

    [HttpPost("{productId:guid}/unit-conversions")]
    [Authorize(Policy = CentralPermissions.Products.Update)]
    public async Task<IActionResult> AddUnitConversion(
        Guid productId, ProductUnitConversionRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await products.AddUnitConversionAsync(productId, request, cancellationToken));

    [HttpPost("{productId:guid}/unit-conversions/{conversionId:guid}/end")]
    [Authorize(Policy = CentralPermissions.Products.Update)]
    public async Task<IActionResult> EndUnitConversion(
        Guid productId, Guid conversionId, EndEffectivePeriodRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await products.EndUnitConversionAsync(productId, conversionId, request, cancellationToken));

    [HttpPost("{productId:guid}/components")]
    [Authorize(Policy = CentralPermissions.Products.Update)]
    public async Task<IActionResult> AddComponent(
        Guid productId, ProductComponentRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await products.AddComponentAsync(productId, request, cancellationToken));

    [HttpPost("{productId:guid}/components/{componentId:guid}/end")]
    [Authorize(Policy = CentralPermissions.Products.Update)]
    public async Task<IActionResult> EndComponent(
        Guid productId, Guid componentId, EndEffectivePeriodRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await products.EndComponentAsync(productId, componentId, request, cancellationToken));
}
