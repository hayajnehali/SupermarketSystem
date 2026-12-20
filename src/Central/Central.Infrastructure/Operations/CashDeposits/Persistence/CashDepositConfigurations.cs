using Central.Domain.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Operations.CashDeposits.Persistence;

/// <summary>
/// يضبط إيداع النقد المركزي ويربطه بأسطر مصادره ضمن الفرع نفسه.
/// </summary>
public sealed class CashDepositConfiguration : IEntityTypeConfiguration<CashDeposit>
{
    public void Configure(EntityTypeBuilder<CashDeposit> builder)
    {
        builder.ToTable("CashDeposits", "operations", table =>
            table.HasCheckConstraint("CK_CashDeposits_DepositStatus_Code", "[DepositStatus] IN (1,2,3,4,5,6)"));
        builder.HasKey(x => x.Id).HasName("PK_CashDeposits");
        builder.Property(x => x.Id).HasColumnName("CashDepositId").ValueGeneratedNever();
        builder.HasAlternateKey(x => new { x.Id, x.SourceBranchId });
        builder.Property(x => x.DepositNumber).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => x.DepositNumber).IsUnique();
        builder.Property(x => x.DepositDate).HasColumnType("date");
        builder.Property(x => x.ExpectedAmount).HasPrecision(18, 3);
        builder.Property(x => x.ReceivedAmount).HasPrecision(18, 3);
        builder.Property(x => x.DifferenceAmount).HasPrecision(18, 3);
        builder.Property(x => x.Status).HasColumnName("DepositStatus").HasConversion<byte>();
        builder.Property(x => x.BankReference).HasMaxLength(150);
        builder.Property(x => x.ReceivedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.ReviewNotes).HasMaxLength(1000);
        builder.Property<Guid?>("ReviewedByUserId");
        builder.Property<DateTime?>("ReviewedAtUtc").HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("CashDepositId", "SourceBranchId")
            .HasPrincipalKey(x => new { x.Id, x.SourceBranchId }).OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يضبط ربط سطر الإيداع بمصدر نقدي واحد ويحفظ مبالغه.
/// </summary>
public sealed class CashDepositLineConfiguration : IEntityTypeConfiguration<CashDepositLine>
{
    public void Configure(EntityTypeBuilder<CashDepositLine> builder)
    {
        builder.ToTable("CashDepositLines", "operations");
        builder.HasKey(x => x.Id).HasName("PK_CashDepositLines");
        builder.Property(x => x.Id).HasColumnName("CashDepositLineId").ValueGeneratedNever();
        builder.Property<Guid>("CashDepositId").IsRequired();
        builder.Property<Guid>("SourceBranchId").IsRequired();
        builder.Property(x => x.SourceCashAmount).HasPrecision(18, 3);
        builder.Property(x => x.IncludedAmount).HasPrecision(18, 3);
        builder.HasIndex(x => x.CashierShiftId).IsUnique().HasDatabaseName("UX_CashDepositLines_CashierShiftId");
        builder.HasIndex(x => x.CashDrawerReconciliationId).IsUnique().HasDatabaseName("UX_CashDepositLines_CashDrawerReconciliationId");
        builder.HasIndex("SourceBranchId", nameof(CashDepositLine.SourceBranchOperationId)).IsUnique()
            .HasDatabaseName("UX_CashDepositLines_SourceBranchId_SourceBranchOperationId");
    }
}
