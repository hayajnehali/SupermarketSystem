using Branch.Domain.Inventory.InventoryBalances;
using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.Warehouses;
using Supermarket.Domain.Shared.Exceptions;

namespace Branch.Domain.Inventory.StockIssuing;

/// <summary>
/// كمية صُرفت من دفعة واحدة في موقع بيع واحد.
/// </summary>
public sealed record IssuedStock(InventoryBatch Batch, WarehouseLocation Location, decimal Quantity);

/// <summary>
/// يختار الدفعات التي يُباع منها: الأقرب انتهاءً أولاً ثم الأقدم استلاماً، ومن مواقع البيع فقط، ولا يصرف منتهياً أو محجوزاً أو معزولاً (BRS-INV-011 إلى 013).
/// </summary>
/// <param name="balances">Every balance with a quantity of the products, in all locations, so that an empty batch is recognized.</param>
/// <param name="batches">The batches of these balances.</param>
/// <param name="warehouses">The warehouses of these balances, with their locations.</param>
public sealed class SellableStock(
    IReadOnlyCollection<InventoryBalance> balances, IReadOnlyCollection<InventoryBatch> batches, IReadOnlyCollection<Warehouse> warehouses)
{
    /// <summary>Takes the whole quantity, in the inventory base unit, or changes nothing and throws.</summary>
    public IReadOnlyList<IssuedStock> Issue(Guid productId, decimal quantity, DateOnly branchDate, DateTime atUtc)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "The quantity must be positive.");
        var sources = FindSourcesInIssueOrder(productId, branchDate);
        var available = sources.Sum(x => x.Balance.AvailableQuantity);
        if (available < quantity)
            throw new RuleViolationException("SellableStock.NotEnough", $"Only {available} can be sold.", available);

        var issued = new List<IssuedStock>();
        foreach (var (balance, batch, location) in sources)
        {
            var taken = Math.Min(balance.AvailableQuantity, quantity - issued.Sum(x => x.Quantity));
            if (taken == 0)
                break;
            balance.Issue(taken, atUtc);
            MarkDepletedWhenEmpty(batch);
            issued.Add(new IssuedStock(batch, location, taken));
        }
        return issued;
    }

    private List<(InventoryBalance Balance, InventoryBatch Batch, WarehouseLocation Location)> FindSourcesInIssueOrder(Guid productId, DateOnly branchDate)
        => [.. balances.Where(x => x.ProductId == productId && x.AvailableQuantity > 0)
            .Select(x => (Balance: x, Batch: batches.Single(b => b.Id == x.InventoryBatchId), Location: FindSellableLocation(x.WarehouseLocationId)))
            .Where(x => x.Location is not null && x.Batch.CanBeIssuedOn(branchDate))
            .Select(x => (x.Balance, x.Batch, Location: x.Location!))
            .OrderBy(x => x.Batch.ExpiryDate is null).ThenBy(x => x.Batch.ExpiryDate).ThenBy(x => x.Batch.ReceivedAtUtc)
            .ThenBy(x => x.Batch.Id).ThenBy(x => x.Location.Code, StringComparer.Ordinal)];

    private WarehouseLocation? FindSellableLocation(Guid locationId)
        => warehouses.Select(x => x.FindActiveLocation(locationId)).FirstOrDefault(x => x is { IsSellableLocation: true });

    private void MarkDepletedWhenEmpty(InventoryBatch batch)
    {
        var everywhere = balances.Where(x => x.InventoryBatchId == batch.Id).ToArray();
        if (everywhere.All(x => x.OnHandQuantity == 0))
            batch.MarkDepleted(0, everywhere.Sum(x => x.ReservedQuantity), everywhere.Sum(x => x.QuarantinedQuantity),
                everywhere.Sum(x => x.OtherUnavailableQuantity));
    }
}
