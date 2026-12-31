using Branch.Domain.Pos.Sales.SalesInvoices;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.InvoiceCancellationRequests;

/// <summary>
/// حالات طلب الإلغاء والتصريح وتطبيق التعويضات المحلية على الفاتورة.
/// </summary>
public enum InvoiceCancellationRequestStatus : byte { Submitted = 1, Approved = 2, Rejected = 3, Expired = 4, Applied = 5 }

/// <summary>
/// جذر طلب إلغاء فرعي يحفظ سبب الطلب ونتيجة Central وتطبيق المعاملة التعويضية.
/// </summary>
public sealed class InvoiceCancellationRequest : AggregateRoot
{
    private InvoiceCancellationRequest() { }
    public Guid SalesInvoiceId { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public InvoiceCancellationRequestStatus Status { get; private set; }
    public static InvoiceCancellationRequest Submit(SalesInvoice invoice, Guid employeeId, DateTime atUtc, string reason)
    { ArgumentNullException.ThrowIfNull(invoice); if (invoice.Status != SalesInvoiceStatus.Completed) throw new InvalidOperationException("Only a completed invoice requires a cancellation request."); if (employeeId == Guid.Empty) throw new ArgumentException("Employee identity is required.", nameof(employeeId)); EnsureUtc(atUtc); ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); if (invoice.CompletedAtUtc > atUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); return new() { SalesInvoiceId = invoice.Id, RequestedByEmployeeId = employeeId, RequestedAtUtc = atUtc, Reason = reason.Trim(), Status = InvoiceCancellationRequestStatus.Submitted }; }
    public void ApplyDecision(bool approved, Guid decisionId) { if (Status != InvoiceCancellationRequestStatus.Submitted) throw new InvalidOperationException("Request already received a decision."); if (decisionId == Guid.Empty) throw new ArgumentException("Decision identity is required.", nameof(decisionId)); Status = approved ? InvoiceCancellationRequestStatus.Approved : InvoiceCancellationRequestStatus.Rejected; }
    public void MarkExpired(DateTime atUtc) { if (Status != InvoiceCancellationRequestStatus.Submitted) throw new InvalidOperationException("Only pending requests can expire."); EnsureUtc(atUtc); if (atUtc < RequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Status = InvoiceCancellationRequestStatus.Expired; }
    public void MarkApplied() { if (Status != InvoiceCancellationRequestStatus.Approved) throw new InvalidOperationException("Only an approved cancellation may be applied."); Status = InvoiceCancellationRequestStatus.Applied; }
    private static void EnsureUtc(DateTime value) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(value)); }
}
