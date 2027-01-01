using Branch.Domain.Pos.Payments.PaymentTransactions;
using Branch.Domain.Pos.Shifts.CashierShifts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Pos.Payments.PaymentTransactions.Persistence;

/// <summary>
/// يضبط أطوال الدفعة وعلاقتها بالوردية، ويمنع تسجيل الدفعة نفسها مرتين.
/// </summary>
public sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.Property(x => x.ExternalReference).HasMaxLength(150);
        builder.Property(x => x.FailureCode).HasMaxLength(80);
        builder.Property(x => x.FailureDescription).HasMaxLength(500);
        builder.HasIndex(x => x.IdempotencyKey).IsUnique();
        builder.HasIndex(x => x.SourceTransactionId);
        builder.HasOne<CashierShift>().WithMany().HasForeignKey(x => x.CashierShiftId);
    }
}
