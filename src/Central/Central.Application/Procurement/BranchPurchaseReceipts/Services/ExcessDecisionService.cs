using Central.Application.Abstractions;
using Central.Application.Procurement.BranchPurchaseReceipts.Errors;
using Central.Application.Procurement.BranchPurchaseReceipts.Repositories;
using Central.Application.Procurement.BranchPurchaseReceipts.Requests;
using Central.Application.Procurement.PurchaseReceiptReviews.Repositories;
using Central.Domain.Procurement.PurchaseReceiptReviews;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Procurement.BranchPurchaseReceipts.Services;

/// <summary>
/// يسجّل قرار المركز في الكميات الزائدة مع سببه وصاحبه؛ يصل القرار إلى الفرع مع المزامنة التالية (BRS-PUR-015 و019).
/// </summary>
public sealed class ExcessDecisionService(
    IBranchPurchaseReceiptRepository receipts,
    IPurchaseReceiptReviewRepository reviews,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    RequestValidator validator)
{
    public async Task<Result> DecideExcessAsync(
        Guid purchaseReceiptId, ExcessDecisionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        var found = await receipts.GetByReceiptIdsAsync([purchaseReceiptId], cancellationToken);
        if (!found.TryGetValue(purchaseReceiptId, out var receipt))
            return Result.Failure(BranchPurchaseReceiptErrors.NotFound(purchaseReceiptId));

        var units = receipt.Lines.ToDictionary(x => x.PurchaseReceiptLineId, x => x.ProductUnitId);
        var precisions = await receipts.GetUnitPrecisionsAsync([.. units.Values.Distinct()], cancellationToken);
        var errors = request.Lines
            .Select((line, index) => units.TryGetValue(line.PurchaseReceiptLineId, out var unitId)
                && decimal.Round(line.ApprovedQuantity, precisions[unitId]) != line.ApprovedQuantity
                    ? BranchPurchaseReceiptErrors.QuantityTooPrecise(index, precisions[unitId]) : null)
            .OfType<Error>().ToArray();
        if (errors.Length > 0)
            return Result.Failure(errors);

        var now = clock.UtcNow.UtcDateTime;
        var decided = ApplicationResults.RunDomainAction(BranchPurchaseReceiptErrors.RuleViolation, () =>
        {
            receipt.DecideExcess(request.Lines.ToDictionary(x => x.PurchaseReceiptLineId, x => x.ApprovedQuantity), now);
            var review = PurchaseReceiptReview.Create(receipt.PurchaseReceiptId);
            review.RecordDecision(PurchaseReceiptDecisionType.ExcessQuantity, request.Reason, actor.RequireUserId(), now,
                request.Lines.Select(x => (x.PurchaseReceiptLineId, x.ApprovedQuantity,
                    x.ApprovedQuantity > 0 ? PurchaseReceiptLineDecisionKind.Approve : PurchaseReceiptLineDecisionKind.Reject, x.Reason)));
            reviews.Add(review);
        });
        return decided.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : decided;
    }
}
