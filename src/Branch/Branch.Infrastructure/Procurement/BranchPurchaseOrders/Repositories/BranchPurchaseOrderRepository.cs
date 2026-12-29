using Branch.Application.Procurement.BranchPurchaseOrders.Repositories;
using Branch.Domain.Procurement.BranchPurchaseOrders;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Procurement.BranchPurchaseOrders.Repositories;

/// <summary>
/// يحمّل أوامر الصفحة دفعة واحدة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchPurchaseOrderRepository(
    IBaseRepository<BranchPurchaseOrder> repository) : IBranchPurchaseOrderRepository
{
    public async Task<IReadOnlyDictionary<Guid, BranchPurchaseOrder>> GetByPurchaseOrderIdsAsync(
        IReadOnlyCollection<Guid> purchaseOrderIds, CancellationToken cancellationToken)
        => await repository.Query()
            .Include(x => x.Lines)
            .Where(x => purchaseOrderIds.Contains(x.PurchaseOrderId))
            .ToDictionaryAsync(x => x.PurchaseOrderId, cancellationToken);

    public void Add(BranchPurchaseOrder order) => repository.Add(order);
}
