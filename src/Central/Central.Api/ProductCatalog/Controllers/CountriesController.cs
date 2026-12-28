using Central.Api.Security.Permissions;
using Central.Application.ProductCatalog.Countries.DTOs;
using Central.Application.ProductCatalog.Countries.Filters;
using Central.Application.ProductCatalog.Countries.ReadServices;
using Central.Application.ProductCatalog.Countries.Requests;
using Central.Application.ProductCatalog.Countries.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Api;

namespace Central.Api.ProductCatalog.Controllers;

/// <summary>
/// نقاط API لإدارة الدول المرجعية من الإدارة المركزية.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class CountriesController(CountryService countries, ICountryReadService reads) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = CentralPermissions.Countries.View)]
    public async Task<ActionResult<ApiResponse<PagedResult<CountryResponse>>>> Search([FromQuery] CountryFilter filter, CancellationToken cancellationToken)
        => this.ToOk(await reads.SearchAsync(filter, cancellationToken));

    [HttpGet("{countryId:guid}")]
    [Authorize(Policy = CentralPermissions.Countries.View)]
    public async Task<ActionResult<ApiResponse<CountryResponse>>> Get(Guid countryId, CancellationToken cancellationToken)
        => this.ToOk(await reads.GetAsync(countryId, cancellationToken));

    [HttpPost]
    [Authorize(Policy = CentralPermissions.Countries.Create)]
    public async Task<IActionResult> Create(CreateCountryRequest request, CancellationToken cancellationToken)
        => this.ToCreated(await countries.CreateAsync(request, cancellationToken), nameof(Get), countryId => new { countryId });

    [HttpPut("{countryId:guid}")]
    [Authorize(Policy = CentralPermissions.Countries.Update)]
    public async Task<IActionResult> Update(Guid countryId, UpdateCountryRequest request, CancellationToken cancellationToken)
        => this.ToNoContent(await countries.UpdateAsync(countryId, request, cancellationToken));

    [HttpPost("{countryId:guid}/deactivate")]
    [Authorize(Policy = CentralPermissions.Countries.Deactivate)]
    public async Task<IActionResult> Deactivate(Guid countryId, CancellationToken cancellationToken)
        => this.ToNoContent(await countries.DeactivateAsync(countryId, cancellationToken));
}
