using Branch.Application.CentralConnection;
using Branch.Application.ProductCatalog.BranchProducts.Repositories;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Application.Synchronization.SyncCheckpoints.Services;
using Branch.Domain.ProductCatalog.BranchProducts;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration;
using Supermarket.Contracts.Integration.BranchReferenceData;
using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Application.ProductCatalog.BranchProducts.Services;

/// <summary>
/// يستلم من المركز المنتجات التي تغيّرت، ويضيفها إلى نسخة الفرع أو يحدّثها.
/// </summary>
public sealed class BranchProductSyncService(
    ICentralConnection central, IBranchProductRepository products, CentralToBranchSync centralToBranch)
{
    /// <summary>Copies one page from Central to the branch.</summary>
    public Task<Result<SyncPageResult>> CopyProductsFromCentralAsync(CancellationToken cancellationToken = default)
        => centralToBranch.CopyPageAsync(new CentralToBranchInstructions<ProductContent, BranchProduct>(
            StreamName: ContractNames.CatalogProductProjectionPublished,
            AskCentral: central.GetProductChangesAsync,
            GetRecordId: fromCentral => fromCentral.ProductId,
            FindInBranch: products.GetByProductIdsAsync,
            CreateForBranch: fromCentral => BranchProduct.CreateFromCentral(fromCentral.ProductId, ToDetails(fromCentral)),
            UpdateInBranch: (inBranch, fromCentral) => inBranch.Update(ToDetails(fromCentral)),
            AddToBranch: products.Add), cancellationToken);

    private static BranchProductDetails ToDetails(ProductContent item) => new(
        item.Sku, new LocalizedString(item.NameAr, item.NameEn), item.RequiresExpiryTracking, item.IsActive,
        [.. item.Units.Select(x => new BranchProductUnitDetails(
            x.ProductUnitId, x.Code, new LocalizedString(x.NameAr, x.NameEn), x.IsInventoryBaseUnit, x.IsSellable,
            x.IsOpenPackAllowed, x.IsWeightBased, x.QuantityPrecision, x.IsActive))],
        [.. item.Barcodes.Select(x => new BranchProductBarcodeDetails(x.ProductBarcodeId, x.Value, x.ProductUnitId, x.IsActive))],
        [.. item.UnitConversions.Select(x => new BranchProductUnitConversionDetails(
            x.ProductUnitConversionId, x.FromProductUnitId, x.ToProductUnitId, x.ConversionFactor, x.EffectiveFromUtc, x.EffectiveToUtc))]);
}
