using Central.Api.Security.Permissions;
using Central.Application.Pricing.PriceVersions.DTOs;
using Central.Application.Pricing.PriceVersions.Filters;
using Central.Application.Pricing.PriceVersions.ReadServices;
using Central.Application.Pricing.PriceVersions.Requests;
using Central.Application.Pricing.PriceVersions.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Pricing.Controllers;

/// <summary>
/// نقاط API لإعداد قوائم الأسعار واعتمادها ونشرها إلى الفروع.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class PriceVersionsController(PriceVersionService versions, IPriceVersionReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.Prices.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<PriceVersionSummaryResponse>>>> Search([FromQuery] PriceVersionFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{priceVersionId:guid}")]
    [Authorize(Policy = CentralPermissions.Prices.View)]
    public async Task<ActionResult<ApiResponse<PriceVersionResponse>>> Get(Guid priceVersionId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(priceVersionId, cancellationToken));

    [HttpPost]
    [Authorize(Policy = CentralPermissions.Prices.Create)]
    public async Task<IActionResult> Create(PriceVersionRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await versions.CreateAsync(request, cancellationToken), nameof(Get), priceVersionId => new { priceVersionId });

    [HttpPut("{priceVersionId:guid}")]
    [Authorize(Policy = CentralPermissions.Prices.Create)]
    public async Task<IActionResult> Update(Guid priceVersionId, PriceVersionRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await versions.UpdateAsync(priceVersionId, request, cancellationToken));

    [HttpPost("{priceVersionId:guid}/approve")]
    [Authorize(Policy = CentralPermissions.Prices.Approve)]
    public async Task<IActionResult> Approve(Guid priceVersionId, CancellationToken cancellationToken)
        => this.ToNoContent(await versions.ApproveAsync(priceVersionId, cancellationToken));

    [HttpPost("{priceVersionId:guid}/publish")]
    [Authorize(Policy = CentralPermissions.Prices.Approve)]
    public async Task<IActionResult> Publish(Guid priceVersionId, CancellationToken cancellationToken)
        => this.ToNoContent(await versions.PublishAsync(priceVersionId, cancellationToken));
}
