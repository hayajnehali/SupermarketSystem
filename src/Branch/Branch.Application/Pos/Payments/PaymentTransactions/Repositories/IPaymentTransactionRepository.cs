using Branch.Domain.Pos.Payments.PaymentTransactions;

namespace Branch.Application.Pos.Payments.PaymentTransactions.Repositories;

/// <summary>Persistence contract for the PaymentTransaction aggregate root.</summary>
public interface IPaymentTransactionRepository
{
    Task<IReadOnlyList<PaymentTransaction>> GetByInvoiceAsync(Guid salesInvoiceId, CancellationToken cancellationToken);
    void Add(PaymentTransaction payment);
}
