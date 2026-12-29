namespace Supermarket.Contracts.Integration.BranchReferenceData;

/// <summary>The last change that the branch stored; zero before its first page.</summary>
public sealed record ChangesRequest(long KnownSequence = 0);
