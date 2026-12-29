namespace Branch.Application.Inventory.InventoryQuarantines.Requests;

/// <summary>Returns the whole quarantined quantity to sale; the reason says what the inspection found.</summary>
public sealed record QuarantineReleaseRequest(string Reason);
