namespace Branch.Domain.Inventory.Stock;

/// <summary>
/// يحدد الحالة التشغيلية للدفعة المخزنية وفق دورة حياتها المعتمدة.
/// </summary>
public enum InventoryBatchStatus : byte
{
    Active = 1,
    Quarantined = 2,
    Expired = 3,
    Depleted = 4,
    Closed = 5
}
