namespace Branch.Application.Synchronization.SyncCheckpoints.Models;

/// <summary>What one page brought.</summary>
/// <param name="Rejected">Records that break the contract; they did not change the data of the branch.</param>
public sealed record ReceivedChanges(int Count, bool HasMore, IReadOnlyList<RejectedRecord> Rejected);
