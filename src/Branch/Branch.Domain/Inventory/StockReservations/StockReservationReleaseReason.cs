namespace Branch.Domain.Inventory.StockReservations;

/// <summary>
/// يحدد السبب المعتمد لتحرير حجز المخزون بناءً على أمر أو حدث صادر من دورة الطلب المركزية.
/// </summary>
public enum StockReservationReleaseReason : byte
{
    OrderCancelled = 1,
    PaymentExpired = 2,
    FulfillmentComplete = 3,
    CentralCommand = 4
}
