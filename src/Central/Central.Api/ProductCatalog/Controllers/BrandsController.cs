using Central.Api.Security.Permissions;
using Central.Application.ProductCatalog.Brands.DTOs;
using Central.Application.ProductCatalog.Brands.Filters;
using Central.Application.ProductCatalog.Brands.ReadServices;
using Central.Application.ProductCatalog.Brands.Requests;
using Central.Application.ProductCatalog.Brands.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.ProductCatalog.Controllers;

/// <summary>
/// نقاط API لإدارة العلامات التجارية من الإدارة المركزية.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class BrandsController(BrandService brands, IBrandReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.Brands.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<BrandResponse>>>> Search([FromQuery] BrandFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{brandId:guid}")]
    [Authorize(Policy = CentralPermissions.Brands.View)]
    public async Task<ActionResult<ApiResponse<BrandResponse>>> Get(Guid brandId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(brandId, cancellationToken));

    [HttpPost]
    [Authorize(Policy = CentralPermissions.Brands.Create)]
    public async Task<IActionResult> Create(CreateBrandRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await brands.CreateAsync(request, cancellationToken), nameof(Get), brandId => new { brandId });

    [HttpPut("{brandId:guid}")]
    [Authorize(Policy = CentralPermissions.Brands.Update)]
    public async Task<IActionResult> Update(Guid brandId, UpdateBrandRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await brands.UpdateAsync(brandId, request, cancellationToken));

    [HttpPost("{brandId:guid}/deactivate")]
    [Authorize(Policy = CentralPermissions.Brands.Deactivate)]
    public async Task<IActionResult> Deactivate(Guid brandId, CancellationToken cancellationToken)
        => this.ToNoContent(await brands.DeactivateAsync(brandId, cancellationToken));
}
