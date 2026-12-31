using Branch.Domain.Inventory.InventoryBalances;
using Branch.Domain.Procurement.PurchaseReceipts;

namespace Branch.Application.Procurement.PurchaseReceipts.Models;

/// <summary>A receipt together with the balances that hold its undecided excess.</summary>
/// <param name="Balances">By the receipt line that the batch came from.</param>
public sealed record ReceiptDecisionTarget(PurchaseReceipt Receipt, IReadOnlyDictionary<Guid, InventoryBalance> Balances);
