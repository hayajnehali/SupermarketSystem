using Central.Api.Security.Permissions;
using Central.Application.ProductCatalog.ProductCategories.DTOs;
using Central.Application.ProductCatalog.ProductCategories.Filters;
using Central.Application.ProductCatalog.ProductCategories.ReadServices;
using Central.Application.ProductCatalog.ProductCategories.Requests;
using Central.Application.ProductCatalog.ProductCategories.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.ProductCatalog.Controllers;

/// <summary>
/// نقاط API لإدارة تصنيفات المنتجات من الإدارة المركزية.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class ProductCategoriesController(ProductCategoryService categories, IProductCategoryReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.ProductCategories.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductCategoryResponse>>>> Search([FromQuery] CategoryFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{categoryId:guid}")]
    [Authorize(Policy = CentralPermissions.ProductCategories.View)]
    public async Task<ActionResult<ApiResponse<ProductCategoryResponse>>> Get(Guid categoryId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(categoryId, cancellationToken));

    [HttpPost]
    [Authorize(Policy = CentralPermissions.ProductCategories.Create)]
    public async Task<IActionResult> Create(CreateProductCategoryRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await categories.CreateAsync(request, cancellationToken), nameof(Get), categoryId => new { categoryId });

    [HttpPut("{categoryId:guid}")]
    [Authorize(Policy = CentralPermissions.ProductCategories.Update)]
    public async Task<IActionResult> Update(Guid categoryId, UpdateProductCategoryRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await categories.UpdateAsync(categoryId, request, cancellationToken));

    [HttpPost("{categoryId:guid}/deactivate")]
    [Authorize(Policy = CentralPermissions.ProductCategories.Deactivate)]
    public async Task<IActionResult> Deactivate(Guid categoryId, CancellationToken cancellationToken)
        => this.ToNoContent(await categories.DeactivateAsync(categoryId, cancellationToken));
}
