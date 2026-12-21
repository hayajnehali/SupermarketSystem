using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Payments.PaymentMethods.Persistence;

/// <summary>
/// يضبط النسخة المعتمدة لطرق الدفع في الفرع مع قيود رمز النوع ووضع التكامل وفهرس الرمز الفريد.
/// </summary>
public sealed class PaymentMethodProjectionConfiguration : IEntityTypeConfiguration<BranchPaymentMethodProjection>
{
    public void Configure(EntityTypeBuilder<BranchPaymentMethodProjection> builder)
    {
        builder.ToTable("PaymentMethods", "payments", table =>
        {
            table.HasCheckConstraint("CK_PaymentMethods_MethodType_Code", "[MethodType] IN (1,2)");
            table.HasCheckConstraint("CK_PaymentMethods_IntegrationMode_Code", "[IntegrationMode] IN (1,2)");
        });
        builder.HasKey(x => x.PaymentMethodId).HasName("PK_PaymentMethods");
        builder.Property(x => x.PaymentMethodId).ValueGeneratedNever();
        builder.Property(x => x.PaymentMethodCode).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.MethodType).IsRequired();
        builder.Property(x => x.PaymentProviderAccountId);
        builder.Property(x => x.IntegrationMode).IsRequired();
        builder.Property(x => x.IsAllowedOffline).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.PaymentMethodCode).IsUnique().HasDatabaseName("UX_PaymentMethods_PaymentMethodCode");
    }
}
