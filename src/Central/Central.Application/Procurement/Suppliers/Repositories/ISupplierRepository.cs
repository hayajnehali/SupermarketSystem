using Central.Application.Procurement.Suppliers.Models;
using Central.Domain.Procurement.Suppliers;

namespace Central.Application.Procurement.Suppliers.Repositories;

/// <summary>
/// Persistence contract for the Supplier aggregate root. A supplier can have thousands of prices, so each method
/// says which part it loads. A part that is not loaded looks empty to Domain, so the caller picks the one its rule needs.
/// </summary>
public interface ISupplierRepository
{
    Task<Supplier?> GetByIdAsync(Guid supplierId, SupplierParts parts, CancellationToken cancellationToken);

    /// <summary>Loads the tracked supplier with every price of one product.</summary>
    Task<Supplier?> GetWithPricesAsync(Guid supplierId, Guid productId, CancellationToken cancellationToken);

    /// <summary>Loads the tracked supplier with every identifier of one product.</summary>
    Task<Supplier?> GetWithIdentifiersAsync(Guid supplierId, Guid productId, CancellationToken cancellationToken);

    Task<bool> ExistsByCodeAsync(string supplierCode, CancellationToken cancellationToken);

    /// <summary>
    /// Checks everything a new identifier refers to in one query; null means that the product does not exist or
    /// does not own the unit.
    /// </summary>
    Task<NewProductIdentifierChecks?> CheckNewIdentifierAsync(
        Guid supplierId, Guid productId, Guid? productUnitId, string? supplierProductCode, string? supplierBarcode,
        CancellationToken cancellationToken);

    void Add(Supplier supplier);
}
