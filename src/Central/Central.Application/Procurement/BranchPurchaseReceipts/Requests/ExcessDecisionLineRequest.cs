namespace Central.Application.Procurement.BranchPurchaseReceipts.Requests;

/// <summary>How much of the excess of one line may be sold, in the unit of the order; zero refuses all of it.</summary>
public sealed record ExcessDecisionLineRequest(Guid PurchaseReceiptLineId, decimal ApprovedQuantity, string? Reason = null);
