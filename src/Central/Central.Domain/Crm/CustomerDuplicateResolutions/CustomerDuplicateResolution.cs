using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Crm.CustomerDuplicateResolutions;

/// <summary>
/// مراحل قرار ربط ملف العميل المكرر بالملف المرجعي.
/// </summary>
public enum CustomerDuplicateResolutionStatus : byte { Proposed = 1, Approved = 2, Rejected = 3, Completed = 4 }

/// <summary>
/// جذر إجراء مركزي لربط ملف عميل مكرر بملف مرجعي دون حذف السجل التاريخي.
/// </summary>
public sealed class CustomerDuplicateResolution : AggregateRoot
{
    private CustomerDuplicateResolution() { }
    public Guid DuplicateCustomerId { get; private set; }
    public Guid CanonicalCustomerId { get; private set; }
    public CustomerDuplicateResolutionStatus Status { get; private set; } = CustomerDuplicateResolutionStatus.Proposed;
    public string Reason { get; private set; } = string.Empty;
    public Guid? DecidedByUserId { get; private set; }
    public DateTime? DecidedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    public static CustomerDuplicateResolution Propose(Guid duplicateCustomerId, Guid canonicalCustomerId, string reason)
    {
        if (duplicateCustomerId == Guid.Empty || canonicalCustomerId == Guid.Empty) throw new ArgumentException("Customer identities are required.");
        if (duplicateCustomerId == canonicalCustomerId) throw new ArgumentException("Duplicate and canonical customers must differ.");
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason));
        return new CustomerDuplicateResolution { DuplicateCustomerId = duplicateCustomerId, CanonicalCustomerId = canonicalCustomerId, Reason = reason };
    }
    public void Approve(Guid actorId, DateTime atUtc) => Decide(CustomerDuplicateResolutionStatus.Approved, actorId, atUtc);
    public void Reject(Guid actorId, DateTime atUtc) => Decide(CustomerDuplicateResolutionStatus.Rejected, actorId, atUtc);
    public void Complete(DateTime atUtc)
    {
        if (Status != CustomerDuplicateResolutionStatus.Approved) throw new InvalidOperationException("Only an approved duplicate resolution can be completed.");
        EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc < DecidedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        CompletedAtUtc = atUtc; Status = CustomerDuplicateResolutionStatus.Completed;
    }
    private void Decide(CustomerDuplicateResolutionStatus next, Guid actorId, DateTime atUtc)
    {
        if (Status != CustomerDuplicateResolutionStatus.Proposed) throw new InvalidOperationException("Only a proposed resolution can be decided.");
        if (actorId == Guid.Empty) throw new ArgumentException("Actor identity cannot be empty.", nameof(actorId));
        EnsureUtc(atUtc, nameof(atUtc)); DecidedByUserId = actorId; DecidedAtUtc = atUtc; Status = next;
    }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
