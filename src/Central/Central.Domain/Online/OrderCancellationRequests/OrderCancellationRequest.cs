using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online.OrderCancellationRequests;

/// <summary>
/// نتيجة قرار مركزي بطلب إلغاء طلب إلكتروني.
/// </summary>
public enum OrderCancellationDecisionType : byte { Approve = 1, Reject = 2 }
/// <summary>
/// مآل بضاعة بند الطلب عند الموافقة على الإلغاء.
/// </summary>
public enum OrderLineCancellationDisposition : byte { AwaitBranchReturnInspection = 1, ReturnToSellableAfterInspection = 2, Quarantine = 3, OtherApprovedDisposition = 4 }

/// <summary>
/// قرار كمية وإجراء محدد لسطر يتأثر بإلغاء طلب بعد بدء التجهيز.
/// </summary>
public sealed class OrderCancellationDecisionLine : EntityBase
{
    private OrderCancellationDecisionLine() { }
    public Guid OrderLineId { get; private set; }
    public OrderLineCancellationDisposition Disposition { get; private set; }
    public decimal Quantity { get; private set; }
    public string? Reason { get; private set; }
    internal static OrderCancellationDecisionLine Create(Guid lineId, OrderLineCancellationDisposition disposition, decimal quantity, string? reason)
    { if (lineId == Guid.Empty) throw new ArgumentException("Order line identity is required.", nameof(lineId)); if (!Enum.IsDefined(disposition)) throw new ArgumentOutOfRangeException(nameof(disposition)); if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity)); if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason)); return new() { OrderLineId = lineId, Disposition = disposition, Quantity = quantity, Reason = reason }; }
}

/// <summary>
/// قرار مركزي ثابت بطلب إلغاء مع نتائج بنود الطلب المتأثرة.
/// </summary>
public sealed class OrderCancellationDecision : EntityBase
{
    private readonly List<OrderCancellationDecisionLine> _lines = [];
    private OrderCancellationDecision() { }
    public OrderCancellationDecisionType Decision { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    public IReadOnlyCollection<OrderCancellationDecisionLine> Lines => _lines.AsReadOnly();
    internal static OrderCancellationDecision Create(OrderCancellationDecisionType decision, string reason, Guid actor, DateTime atUtc, IEnumerable<(Guid LineId, OrderLineCancellationDisposition Disposition, decimal Quantity, string? Reason)> lines)
    { if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision)); EnsureRequiredText(reason, 1000, nameof(reason)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); EnsureUtc(atUtc); ArgumentNullException.ThrowIfNull(lines); var items = lines.ToArray(); if (items.Select(x => x.LineId).Distinct().Count() != items.Length) throw new ArgumentException("Order lines must be unique.", nameof(lines)); var result = new OrderCancellationDecision { Decision = decision, Reason = reason, DecidedByUserId = actor, DecidedAtUtc = atUtc }; if (decision == OrderCancellationDecisionType.Reject && items.Length > 0) throw new ArgumentException("Rejected cancellations cannot carry product disposition lines.", nameof(lines)); foreach (var item in items) result._lines.Add(OrderCancellationDecisionLine.Create(item.LineId, item.Disposition, item.Quantity, item.Reason)); return result; }
    private static void EnsureRequiredText(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// جذر طلب إلغاء مركزي يحفظ سبب الفرع وقرار الإلغاء الوحيد وسلامة بنود الطلب.
/// </summary>
public sealed class OrderCancellationRequest : AggregateRoot
{
    private OrderCancellationRequest() { }
    public Guid OrderId { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public OrderCancellationDecision? Decision { get; private set; }
    public static OrderCancellationRequest Request(Guid orderId, Guid employeeId, DateTime atUtc, string reason)
    { if (orderId == Guid.Empty || employeeId == Guid.Empty) throw new ArgumentException("Order and employee identities are required."); EnsureUtc(atUtc); EnsureRequiredText(reason, 1000, nameof(reason)); return new() { OrderId = orderId, RequestedByEmployeeId = employeeId, RequestedAtUtc = atUtc, Reason = reason }; }
    public OrderCancellationDecision Decide(OrderCancellationDecisionType decision, string reason, Guid actor, DateTime atUtc, IEnumerable<(Guid LineId, OrderLineCancellationDisposition Disposition, decimal Quantity, string? Reason)> lines)
    { if (Decision is not null) throw new InvalidOperationException("Cancellation request already has a final decision."); if (atUtc < RequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); var item = OrderCancellationDecision.Create(decision, reason, actor, atUtc, lines); Decision = item; return item; }
    private static void EnsureRequiredText(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}
