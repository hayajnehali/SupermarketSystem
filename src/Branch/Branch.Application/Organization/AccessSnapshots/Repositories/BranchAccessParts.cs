namespace Branch.Application.Organization.AccessSnapshots.Repositories;

/// <summary>The child lists of a snapshot that a use case reads; a list that is not loaded looks empty to Domain.</summary>
[Flags]
public enum BranchAccessParts { None = 0, Employees = 1, Devices = 2 }
