using Central.Application.Procurement.PurchaseReceiptReviews.Repositories;
using Central.Domain.Procurement.PurchaseReceiptReviews;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Procurement.PurchaseReceiptReviews.Repositories;

/// <summary>
/// يفوّض إضافة المراجعة للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class PurchaseReceiptReviewRepository(IBaseRepository<PurchaseReceiptReview> repository) : IPurchaseReceiptReviewRepository
{
    public void Add(PurchaseReceiptReview review) => repository.Add(review);
}
