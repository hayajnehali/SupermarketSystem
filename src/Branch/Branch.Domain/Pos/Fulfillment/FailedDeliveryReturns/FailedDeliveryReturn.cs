using Branch.Domain.Pos.Fulfillment.DeliveryAttempts;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Fulfillment.FailedDeliveryReturns;

/// <summary>
/// حالات استلام البضاعة المرتجعة بعد فشل توصيل الطلب.
/// </summary>
public enum FailedDeliveryReturnStatus : byte { Expected = 1, Received = 2, InspectionPending = 3, Inspected = 4, Closed = 5 }
/// <summary>
/// نتائج فحص بضاعة طلب أعيد إلى الفرع بعد فشل التوصيل.
/// </summary>
public enum DeliveryReturnInspectionOutcome : byte { Sellable = 1, Quarantine = 2, DamagedOrExpired = 3 }

/// <summary>
/// سطر كمية فعلية عادت إلى الفرع ضمن إرجاع فشل التوصيل.
/// </summary>
public sealed class FailedDeliveryReturnLine : EntityBase
{
    private FailedDeliveryReturnLine() { }
    public Guid OrderLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal ReturnedQuantity { get; private set; }
    internal static FailedDeliveryReturnLine Create(Guid orderLineId, Guid productId, Guid unitId, decimal quantity)
    { if (orderLineId == Guid.Empty || productId == Guid.Empty || unitId == Guid.Empty) throw new ArgumentException("Order line, product and unit identities are required."); if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity)); return new() { OrderLineId = orderLineId, ProductId = productId, ProductUnitId = unitId, ReturnedQuantity = quantity }; }
}

/// <summary>
/// فحص جزء من سطر مرتجع للتوصيل قبل إعادته إلى المخزون.
/// </summary>
public sealed class DeliveryReturnInspection : EntityBase
{
    private DeliveryReturnInspection() { }
    public Guid ReturnLineId { get; private set; }
    public decimal InspectedQuantity { get; private set; }
    public DeliveryReturnInspectionOutcome Outcome { get; private set; }
    public Guid InspectedByEmployeeId { get; private set; }
    public DateTime InspectedAtUtc { get; private set; }
    internal static DeliveryReturnInspection Create(Guid lineId, decimal quantity, DeliveryReturnInspectionOutcome outcome, Guid employee, DateTime atUtc)
    { if (lineId == Guid.Empty || employee == Guid.Empty) throw new ArgumentException("Line and employee identities are required."); if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity)); if (!Enum.IsDefined(outcome)) throw new ArgumentOutOfRangeException(nameof(outcome)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { ReturnLineId = lineId, InspectedQuantity = quantity, Outcome = outcome, InspectedByEmployeeId = employee, InspectedAtUtc = atUtc }; }
}

/// <summary>
/// جذر إرجاع محاولة توصيل فاشلة مع سطوره وفحوص البضاعة المستلمة.
/// </summary>
public sealed class FailedDeliveryReturn : AggregateRoot
{
    private readonly List<FailedDeliveryReturnLine> _lines = [];
    private readonly List<DeliveryReturnInspection> _inspections = [];
    private FailedDeliveryReturn() { }
    public Guid DeliveryAttemptId { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid ReceivedByEmployeeId { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
    public FailedDeliveryReturnStatus Status { get; private set; }
    public IReadOnlyCollection<FailedDeliveryReturnLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<DeliveryReturnInspection> Inspections => _inspections.AsReadOnly();
    public static FailedDeliveryReturn Receive(DeliveryAttempt attempt, Guid employeeId, DateTime atUtc)
    { ArgumentNullException.ThrowIfNull(attempt); if (attempt.Status != DeliveryAttemptStatus.Failed) throw new InvalidOperationException("Only a failed delivery can be returned."); if (employeeId == Guid.Empty) throw new ArgumentException("Employee identity is required.", nameof(employeeId)); if (atUtc.Kind != DateTimeKind.Utc || atUtc < attempt.AttemptedAtUtc) throw new ArgumentException("Receipt timestamp must be UTC after the attempt.", nameof(atUtc)); return new() { DeliveryAttemptId = attempt.Id, OrderId = attempt.OrderId, ReceivedByEmployeeId = employeeId, ReceivedAtUtc = atUtc, Status = FailedDeliveryReturnStatus.Received }; }
    public FailedDeliveryReturnLine AddLine(Guid orderLineId, Guid productId, Guid unitId, decimal quantity) { if (Status != FailedDeliveryReturnStatus.Received) throw new InvalidOperationException("Lines can only be added when return is received."); if (_lines.Any(x => x.OrderLineId == orderLineId)) throw new InvalidOperationException("Order line can appear once per failed delivery return."); var line = FailedDeliveryReturnLine.Create(orderLineId, productId, unitId, quantity); _lines.Add(line); return line; }
    public DeliveryReturnInspection Inspect(Guid lineId, decimal quantity, DeliveryReturnInspectionOutcome outcome, Guid employee, DateTime atUtc) { if (Status is not (FailedDeliveryReturnStatus.Received or FailedDeliveryReturnStatus.InspectionPending)) throw new InvalidOperationException("Return is not awaiting inspection."); var line = _lines.SingleOrDefault(x => x.Id == lineId) ?? throw new ArgumentException("Return line does not belong to this return.", nameof(lineId)); if (_inspections.Where(x => x.ReturnLineId == lineId).Sum(x => x.InspectedQuantity) + quantity > line.ReturnedQuantity) throw new ArgumentOutOfRangeException(nameof(quantity)); var result = DeliveryReturnInspection.Create(lineId, quantity, outcome, employee, atUtc); _inspections.Add(result); Status = FailedDeliveryReturnStatus.InspectionPending; if (_lines.All(x => _inspections.Where(i => i.ReturnLineId == x.Id).Sum(i => i.InspectedQuantity) == x.ReturnedQuantity)) Status = FailedDeliveryReturnStatus.Inspected; return result; }
    public void Close() { if (Status != FailedDeliveryReturnStatus.Inspected) throw new InvalidOperationException("Every returned quantity must be inspected before close."); Status = FailedDeliveryReturnStatus.Closed; }
}
