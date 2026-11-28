namespace Branch.Domain.Inventory.Warehouses;

/// <summary>
/// يحدد نوع موقع التخزين داخل المستودع، ويستخدم لتصنيف أرضية البيع والمخزن الخلفي والتبريد والمواقع الأخرى.
/// </summary>
public enum WarehouseLocationType : byte
{
    SalesFloor = 1,
    Backroom = 2,
    Refrigerator = 3,
    Other = 4
}
