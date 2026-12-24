using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Crm.Persistence;

/// <summary>
/// يمثّل إعداد إسقاط العميل في الفرع مع الفهارس الفريدة المعتمدة لرقم العميل والهاتف والمستخدم.
/// </summary>
public sealed class BranchCustomerProjectionConfiguration
    : IEntityTypeConfiguration<BranchCustomerProjection>
{
    public void Configure(EntityTypeBuilder<BranchCustomerProjection> builder)
    {
        builder.ToTable("Customers", "crm");
        builder.HasKey(x => x.CustomerId).HasName("PK_Customers");
        builder.Property(x => x.CustomerId).ValueGeneratedNever();
        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.CustomerNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NormalizedPhone).HasMaxLength(32).IsRequired();
        builder.Property(x => x.PhoneVerifiedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property(x => x.CustomerStatus).IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        // TD-32I §4 requires unique normalized phone, customer number and user id for the projection copy.
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.HasIndex(x => x.CustomerNumber).IsUnique();
        builder.HasIndex(x => x.NormalizedPhone).IsUnique();
    }
}

/// <summary>
/// يمثّل إعداد إسقاط حساب الولاء في الفرع مع قيد الحالة والفهرس الفريد للعميل.
/// </summary>
public sealed class BranchLoyaltyAccountProjectionConfiguration
    : IEntityTypeConfiguration<BranchLoyaltyAccountProjection>
{
    public void Configure(EntityTypeBuilder<BranchLoyaltyAccountProjection> builder)
    {
        builder.ToTable("LoyaltyAccounts", "crm", table =>
            table.HasCheckConstraint("CK_LoyaltyAccounts_AccountStatus_Code", "[AccountStatus] IN (1,2)"));
        builder.HasKey(x => x.LoyaltyAccountId).HasName("PK_LoyaltyAccounts");
        builder.Property(x => x.LoyaltyAccountId).ValueGeneratedNever();
        builder.Property(x => x.CustomerId).IsRequired();
        builder.Property(x => x.AccountStatus).IsRequired();
        builder.Property(x => x.CurrentPointsBalance).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.CustomerId).IsUnique();
    }
}

/// <summary>
/// يمثّل إعداد حدث نقاط الولاء المحلي مع قيدي النوع والمصدر والفهرس الفريد لمفتاح العملية.
/// </summary>
public sealed class BranchLoyaltyPointTransactionProjectionConfiguration
    : IEntityTypeConfiguration<BranchLoyaltyPointTransactionProjection>
{
    public void Configure(EntityTypeBuilder<BranchLoyaltyPointTransactionProjection> builder)
    {
        builder.ToTable("LoyaltyPointTransactions", "crm", table =>
        {
            table.HasCheckConstraint("CK_LoyaltyPointTransactions_TransactionType_Code",
                "[TransactionType] IN (1,2,3,4,5,6)");
            table.HasCheckConstraint("CK_LoyaltyPointTransactions_SourceType_Code",
                "[SourceType] IN (1,2,3,4,5)");
        });
        builder.HasKey(x => x.LoyaltyPointTransactionId).HasName("PK_LoyaltyPointTransactions");
        builder.Property(x => x.LoyaltyPointTransactionId).ValueGeneratedNever();
        builder.Property(x => x.LoyaltyAccountId).IsRequired();
        builder.Property(x => x.TransactionType).IsRequired();
        builder.Property(x => x.PointsDelta).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.MonetaryValue).HasPrecision(18, 3);
        builder.Property(x => x.SourceType).IsRequired();
        builder.Property(x => x.SourceTransactionId).IsRequired();
        builder.Property(x => x.RuleVersion).IsRequired();
        builder.Property(x => x.OccurredAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.OperationId).IsUnique();
    }
}
