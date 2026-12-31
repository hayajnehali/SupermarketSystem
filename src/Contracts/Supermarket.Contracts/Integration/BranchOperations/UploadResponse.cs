namespace Supermarket.Contracts.Integration.BranchOperations;

/// <summary>Central stored every sent record except the refused ones.</summary>
public sealed record UploadResponse(IReadOnlyList<RefusedRecord> Refused);

/// <summary>A record that Central did not store, and why.</summary>
public sealed record RefusedRecord(Guid RecordId, string Reason);
