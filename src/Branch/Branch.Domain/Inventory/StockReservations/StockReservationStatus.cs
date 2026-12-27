namespace Branch.Domain.Inventory.StockReservations;

/// <summary>
/// يحدد حالة حجز مخزون الفرع ضمن دورة الحجز التي ينسقها Central.
/// </summary>
public enum StockReservationStatus : byte
{
    Pending = 1,
    Accepted = 2,
    Released = 3,
    Consumed = 4,
    Rejected = 5,
    Expired = 6
}
