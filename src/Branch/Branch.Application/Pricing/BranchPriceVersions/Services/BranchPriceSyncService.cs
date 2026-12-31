using Branch.Application.CentralConnection;
using Branch.Application.Pricing.BranchPriceVersions.Repositories;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Application.Synchronization.SyncCheckpoints.Services;
using Branch.Domain.Pricing.BranchPriceVersions;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Branch.Application.Pricing.BranchPriceVersions.Services;

/// <summary>
/// يستلم من المركز قوائم الأسعار المنشورة، ومنها ما يبدأ لاحقاً، فيعمل السعر الجديد في موعده دون إنترنت.
/// </summary>
public sealed class BranchPriceSyncService(
    ICentralConnection central, IBranchPriceVersionRepository versions, CentralToBranchSync centralToBranch)
{
    /// <summary>Copies one page from Central to the branch.</summary>
    public Task<Result<SyncPageResult>> CopyPricesFromCentralAsync(CancellationToken cancellationToken = default)
        => centralToBranch.CopyPageAsync(new CentralToBranchInstructions<PriceVersionContent, BranchPriceVersion>(
            StreamName: ContractNames.PriceVersionPublished,
            AskCentral: central.GetPublishedPricesAsync,
            GetRecordId: fromCentral => fromCentral.PriceVersionId,
            FindInBranch: versions.GetByPriceVersionIdsAsync,
            CreateForBranch: fromCentral => BranchPriceVersion.CreateFromCentral(
                fromCentral.PriceVersionId,
                new BranchPriceVersionDetails(fromCentral.VersionNumber, fromCentral.CurrencyCode, fromCentral.EffectiveFromUtc, fromCentral.EffectiveToUtc),
                [.. fromCentral.Prices.Select(x => new BranchProductPriceItem(x.ProductId, x.ProductUnitId, x.UnitPrice))]),
            // A published list never changes, so one that arrives again has nothing new.
            UpdateInBranch: (_, _) => { },
            AddToBranch: versions.Add), cancellationToken);
}
