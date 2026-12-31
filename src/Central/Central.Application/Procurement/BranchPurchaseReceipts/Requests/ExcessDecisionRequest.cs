namespace Central.Application.Procurement.BranchPurchaseReceipts.Requests;

/// <summary>The decision of Central on every line with excess. It is final.</summary>
public sealed record ExcessDecisionRequest(string Reason, IReadOnlyList<ExcessDecisionLineRequest> Lines);
