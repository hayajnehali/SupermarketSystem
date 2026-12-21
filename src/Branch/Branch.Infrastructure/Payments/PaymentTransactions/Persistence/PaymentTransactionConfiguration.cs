using Branch.Domain.Pos.Payments;
using Branch.Domain.Pos.Sales;
using Branch.Infrastructure.Payments.PaymentMethods.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Payments.PaymentTransactions.Persistence;

/// <summary>
/// يضبط معاملات الدفع المحلية لنقاط البيع وقيود حالاتها ومصدرها وربطها بالفاتورة وطريقة الدفع.
/// </summary>
public sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("PaymentTransactions", "payments", table =>
        {
            table.HasCheckConstraint("CK_PaymentTransactions_TransactionStatus_Code", "[TransactionStatus] IN (1,2,3,4,5)");
            table.HasCheckConstraint("CK_PaymentTransactions_SourceType_Code", "[SourceType] IN (1)");
            table.HasCheckConstraint("CK_PaymentTransactions_ConfirmationSource_Code", "[ConfirmationSource] IN (1)");
            table.HasCheckConstraint("CK_PaymentTransactions_Amount_Positive", "[Amount] > 0");
        });
        builder.HasKey(x => x.Id).HasName("PK_PaymentTransactions");
        builder.Property(x => x.Id).HasColumnName("PaymentTransactionId").ValueGeneratedNever();
        builder.Property(x => x.PaymentMethodId).IsRequired();
        builder.Property<Guid?>("PaymentProviderAccountId");
        builder.Property(x => x.SourceType).HasColumnName("SourceType").HasConversion<byte>().IsRequired();
        builder.Property(x => x.SourceTransactionId).IsRequired();
        builder.Ignore(x => x.BranchId);
        builder.Ignore(x => x.CashierShiftId);
        builder.Ignore(x => x.POSDeviceId);
        builder.Property<Guid?>("PersistedBranchId").HasColumnName("BranchId");
        builder.Property(x => x.Amount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.CurrencyCode).HasColumnType("char(3)").IsRequired();
        builder.Property(x => x.TransactionStatus).HasColumnName("TransactionStatus")
            .HasConversion<byte>().IsRequired();
        builder.Property(x => x.ExternalReference).HasMaxLength(150);
        builder.Property(x => x.IdempotencyKey).IsRequired();
        builder.Property(x => x.InitiatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.ConfirmedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.ConfirmationSource).HasColumnName("ConfirmationSource")
            .HasConversion<byte>().IsRequired();
        builder.Property(x => x.ConfirmedByEmployeeId);
        builder.Property(x => x.FailureCode).HasMaxLength(80);
        builder.Property(x => x.FailureDescription).HasMaxLength(500);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.Property<Guid>("SourceBranchId").IsRequired();
        builder.Property<Guid>("SourceRecordId").IsRequired();

        builder.HasIndex(x => x.IdempotencyKey).IsUnique().HasDatabaseName("UX_PaymentTransactions_IdempotencyKey");
        builder.HasOne<BranchPaymentMethodProjection>().WithMany().HasForeignKey(x => x.PaymentMethodId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<SalesInvoice>().WithMany().HasForeignKey(x => x.SourceTransactionId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
