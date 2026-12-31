namespace Branch.Application.Synchronization.SyncCheckpoints.Models;

/// <summary>What one page did, in either direction.</summary>
/// <param name="Rejected">Records that the other side of the page refused; its data did not change.</param>
public sealed record SyncPageResult(int Count, bool HasMore, IReadOnlyList<RejectedRecord> Rejected);
