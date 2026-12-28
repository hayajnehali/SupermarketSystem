using Central.Application.Procurement.Suppliers.DTOs;
using Central.Application.Procurement.Suppliers.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Procurement.Suppliers.ReadServices;

/// <summary>Read-only supplier queries that project straight to response models.</summary>
public interface ISupplierReadService
{
    Task<Result<PagedResult<SupplierSummaryResponse>>> SearchAsync(SupplierFilter filter, CancellationToken cancellationToken);
    Task<Result<SupplierResponse>> GetAsync(Guid supplierId, CancellationToken cancellationToken);
    Task<Result<PagedResult<SupplierProductPriceResponse>>> SearchPricesAsync(
        SupplierProductPriceFilter filter, CancellationToken cancellationToken);
    Task<Result<PagedResult<SupplierProductIdentifierResponse>>> SearchIdentifiersAsync(
        SupplierProductIdentifierFilter filter, CancellationToken cancellationToken);
}
