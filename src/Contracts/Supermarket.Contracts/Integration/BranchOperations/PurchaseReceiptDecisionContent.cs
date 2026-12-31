namespace Supermarket.Contracts.Integration.BranchOperations;

/// <summary>
/// قرار المركز في الكميات الزائدة لاستلام واحد؛ ما لم يُعتمد منها يُعاد إلى المورد.
/// </summary>
public sealed record PurchaseReceiptDecisionContent(
    Guid PurchaseReceiptId, DateTime DecidedAtUtc, IReadOnlyList<PurchaseReceiptLineDecisionContent> Lines);

/// <summary>How much of the excess of one line may be sold.</summary>
public sealed record PurchaseReceiptLineDecisionContent(Guid PurchaseReceiptLineId, decimal ApprovedExcessQuantity);
