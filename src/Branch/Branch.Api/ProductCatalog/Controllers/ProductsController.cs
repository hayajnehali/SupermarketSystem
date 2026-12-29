using System.ComponentModel.DataAnnotations;
using Branch.Api.Security.Permissions;
using Branch.Application.ProductCatalog.BranchProducts.DTOs;
using Branch.Application.ProductCatalog.BranchProducts.Filters;
using Branch.Application.ProductCatalog.BranchProducts.ReadServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Branch.Api.ProductCatalog.Controllers;

/// <summary>
/// نقاط API لقراءة منتجات الفرع كما وصلت من المركز؛ لا يعدّلها الفرع.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController(IBranchProductReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = BranchPermissions.Products.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchProductSummaryResponse>>>> Search([FromQuery] BranchProductFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{productId:guid}")]
    [Authorize(Policy = BranchPermissions.Products.View)]
    public async Task<ActionResult<ApiResponse<BranchProductResponse>>> Get(Guid productId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(productId, cancellationToken));

    [HttpGet("by-barcode/{barcode}")]
    [Authorize(Policy = BranchPermissions.Products.View)]
    public async Task<ActionResult<ApiResponse<BranchProductResponse>>> GetByBarcode(
        [Required(ErrorMessage = ValidationMessageKeys.Required)] string barcode, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetByBarcodeAsync(barcode, cancellationToken));
}
