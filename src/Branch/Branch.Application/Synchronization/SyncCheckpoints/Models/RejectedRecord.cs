namespace Branch.Application.Synchronization.SyncCheckpoints.Models;

/// <summary>A record that the branch refused, and why.</summary>
public sealed record RejectedRecord(Guid RecordId, string Reason);
