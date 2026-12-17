using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Sales;

/// <summary>
/// قرار نهائي مركزي بالموافقة أو الرفض لطلب إلغاء فاتورة مدفوعة.
/// </summary>
public sealed class InvoiceCancellationDecision : EntityBase
{
    private InvoiceCancellationDecision() { }
    public bool IsApproved { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    internal static InvoiceCancellationDecision Create(bool approved, string reason, Guid actor, DateTime atUtc)
    { ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { IsApproved = approved, Reason = reason.Trim(), DecidedByUserId = actor, DecidedAtUtc = atUtc }; }
}

/// <summary>
/// جذر نسخة مراجعة مركزية لطلب إلغاء فاتورة؛ لكل طلب قرار نهائي واحد.
/// </summary>
public sealed class InvoiceCancellationReview : AggregateRoot
{
    private InvoiceCancellationReview() { }
    public Guid SourceRequestId { get; private set; }
    public InvoiceCancellationDecision? Decision { get; private set; }
    public static InvoiceCancellationReview Create(Guid sourceRequestId) { if (sourceRequestId == Guid.Empty) throw new ArgumentException("Request identity is required.", nameof(sourceRequestId)); return new() { SourceRequestId = sourceRequestId }; }
    public InvoiceCancellationDecision Decide(bool approved, string reason, Guid actor, DateTime atUtc)
    { if (Decision is not null) throw new InvalidOperationException("A request can receive only one final decision."); var result = InvoiceCancellationDecision.Create(approved, reason, actor, atUtc); Decision = result; return result; }
}

/// <summary>
/// قرار مركزي نهائي باستثناء مرتجع لا يملك فاتورة أصلية.
/// </summary>
public sealed class SalesReturnExceptionDecision : AggregateRoot
{
    private SalesReturnExceptionDecision() { }
    public Guid SourceSalesReturnId { get; private set; }
    public bool IsApproved { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    public static SalesReturnExceptionDecision Decide(Guid returnId, bool approved, string reason, Guid actor, DateTime atUtc)
    { if (returnId == Guid.Empty || actor == Guid.Empty) throw new ArgumentException("Return and actor identities are required."); ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { SourceSalesReturnId = returnId, IsApproved = approved, Reason = reason.Trim(), DecidedByUserId = actor, DecidedAtUtc = atUtc }; }
}
