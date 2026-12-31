using Central.Domain.Procurement.PurchaseReceiptReviews;

namespace Central.Application.Procurement.PurchaseReceiptReviews.Repositories;

/// <summary>Persistence contract for the PurchaseReceiptReview aggregate root.</summary>
public interface IPurchaseReceiptReviewRepository
{
    void Add(PurchaseReceiptReview review);
}
