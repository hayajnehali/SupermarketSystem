using Branch.Application.Pos.Payments.PaymentTransactions.Repositories;
using Branch.Domain.Pos.Payments.PaymentTransactions;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Pos.Payments.PaymentTransactions.Repositories;

/// <summary>
/// يحمّل دفعات الفاتورة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class PaymentTransactionRepository(IBaseRepository<PaymentTransaction> repository) : IPaymentTransactionRepository
{
    public async Task<IReadOnlyList<PaymentTransaction>> GetByInvoiceAsync(Guid salesInvoiceId, CancellationToken cancellationToken)
        => await repository.Query()
            .Where(x => x.SourceType == PaymentSourceType.PosInvoice && x.SourceTransactionId == salesInvoiceId)
            .ToListAsync(cancellationToken);

    public void Add(PaymentTransaction payment) => repository.Add(payment);
}
