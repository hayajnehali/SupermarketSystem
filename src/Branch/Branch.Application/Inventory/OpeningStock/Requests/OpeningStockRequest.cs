namespace Branch.Application.Inventory.OpeningStock.Requests;

/// <summary>All stock that a product already has in the branch, entered once and in its inventory base unit.</summary>
public sealed record OpeningStockRequest(Guid ProductId, IReadOnlyList<OpeningStockLineRequest> Lines);
