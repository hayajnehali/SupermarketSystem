namespace Central.Application.Sales.BranchCashierShifts.Requests;

/// <summary>The note of a review step. It is required for an investigation and for the approval that ends one.</summary>
public sealed record CashReviewNoteRequest(string? Note);
