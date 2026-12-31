using Central.Api.Security.Permissions;
using Central.Application.Pricing.SellingPrices.DTOs;
using Central.Application.Pricing.SellingPrices.Filters;
using Central.Application.Pricing.SellingPrices.ReadServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.Pricing.Controllers;

/// <summary>
/// نقاط API لقراءة الأسعار السارية والوحدات التي ليس لها سعر وسجل الأسعار؛ التغيير يتم بقائمة أسعار فقط.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class SellingPricesController(ISellingPriceReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.Prices.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<SellingPriceResponse>>>> Search([FromQuery] SellingPriceFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("history")]
    [Authorize(Policy = CentralPermissions.Prices.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<SellingPriceHistoryResponse>>>> SearchHistory([FromQuery] SellingPriceHistoryFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchHistoryAsync(filter, cancellationToken));
}
