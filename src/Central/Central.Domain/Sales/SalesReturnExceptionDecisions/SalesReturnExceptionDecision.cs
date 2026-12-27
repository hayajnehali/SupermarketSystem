using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Sales.SalesReturnExceptionDecisions;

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
