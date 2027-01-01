namespace Branch.Application.Inventory.InventoryMovements.Models;

/// <summary>What caused a movement; stored with it, so the values never change.</summary>
public static class InventorySources
{
    public const string OpeningStock = "OpeningStock";
    public const string LocationTransfer = "LocationTransfer";
    public const string Quarantine = "InventoryQuarantine";
    public const string PurchaseReceipt = "PurchaseReceipt";
    public const string SalesInvoice = "SalesInvoice";
}
