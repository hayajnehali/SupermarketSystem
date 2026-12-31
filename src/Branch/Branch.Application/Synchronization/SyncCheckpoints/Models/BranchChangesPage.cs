namespace Branch.Application.Synchronization.SyncCheckpoints.Models;

/// <summary>Records of the branch that changed after a known sequence, ready to be sent to Central.</summary>
public sealed record BranchChangesPage<T>(IReadOnlyList<T> Items, long Sequence, bool HasMore);
