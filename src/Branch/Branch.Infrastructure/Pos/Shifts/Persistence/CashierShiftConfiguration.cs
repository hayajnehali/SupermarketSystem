using Branch.Domain.Pos.Shifts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Pos.Shifts.Persistence;

/// <summary>
/// يضبط وردية الكاشير ودورة حياتها وفهرس الوردية النشطة الوحيدة للكاشير.
/// </summary>
public sealed class CashierShiftConfiguration : IEntityTypeConfiguration<CashierShift>
{
    public void Configure(EntityTypeBuilder<CashierShift> builder)
    {
        builder.ToTable("CashierShifts", "sales", table =>
            table.HasCheckConstraint("CK_CashierShifts_ShiftStatus_Code", "[ShiftStatus] IN (1,2,3)"));
        builder.HasKey(x => x.Id).HasName("PK_CashierShifts");
        builder.Property(x => x.Id).HasColumnName("CashierShiftId").ValueGeneratedNever();
        builder.Property(x => x.PosDeviceId).HasColumnName("POSDeviceId");
        builder.Property(x => x.Status).HasColumnName("ShiftStatus").HasConversion<byte>();
        builder.Property(x => x.OpenedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.OpeningCashAmount).HasPrecision(18, 3);
        builder.Property(x => x.ClosedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.CashierEmployeeId).IsUnique()
            .HasFilter("[ShiftStatus] = 1")
            .HasDatabaseName("UX_CashierShifts_CashierEmployeeId");
        builder.HasIndex(x => new { x.CashierEmployeeId, x.Status, x.OpenedAtUtc })
            .HasDatabaseName("IX_CashierShifts_CashierEmployeeId_ShiftStatus_OpenedAtUtc");
        builder.HasIndex(x => new { x.PosDeviceId, x.Status })
            .HasDatabaseName("IX_CashierShifts_POSDeviceId_ShiftStatus");

        builder.HasMany(x => x.CashDrawerTransactions).WithOne().HasForeignKey(x => x.CashierShiftId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.CashDrawerTransactions).HasField("_cashDrawerTransactions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne(x => x.Reconciliation).WithOne().HasForeignKey<CashDrawerReconciliation>(x => x.CashierShiftId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط حركة درج النقد غير القابلة للتعديل وعلاقتها بالوردية الأم.
/// </summary>
public sealed class CashDrawerTransactionConfiguration : IEntityTypeConfiguration<CashDrawerTransaction>
{
    public void Configure(EntityTypeBuilder<CashDrawerTransaction> builder)
    {
        builder.ToTable("CashDrawerTransactions", "sales", table =>
            table.HasCheckConstraint("CK_CashDrawerTransactions_TransactionType_Code", "[TransactionType] IN (1,2,3,4,5,6)"));
        builder.HasKey(x => x.Id).HasName("PK_CashDrawerTransactions");
        builder.Property(x => x.Id).HasColumnName("CashDrawerTransactionId").ValueGeneratedNever();
        builder.Property(x => x.TransactionType).HasConversion<byte>();
        builder.Property(x => x.Amount).HasPrecision(18, 3);
        builder.Property(x => x.SourceTransactionType).HasMaxLength(80);
        builder.Property(x => x.RecordedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.Reason).HasMaxLength(500);
    }
}

/// <summary>
/// يضبط تسوية درج النقد النهائية لوردية واحدة مع مفتاح تفرد يمنع تسوية ثانية لنفس الوردية.
/// </summary>
public sealed class CashDrawerReconciliationConfiguration : IEntityTypeConfiguration<CashDrawerReconciliation>
{
    public void Configure(EntityTypeBuilder<CashDrawerReconciliation> builder)
    {
        builder.ToTable("CashDrawerReconciliations", "sales");
        builder.HasKey(x => x.Id).HasName("PK_CashDrawerReconciliations");
        builder.Property(x => x.Id).HasColumnName("CashDrawerReconciliationId").ValueGeneratedNever();
        builder.Property(x => x.ExpectedCashAmount).HasPrecision(18, 3);
        builder.Property(x => x.CountedCashAmount).HasPrecision(18, 3);
        builder.Property(x => x.DifferenceAmount).HasPrecision(18, 3);
        builder.Property(x => x.DifferenceReason).HasMaxLength(1000);
        builder.Property(x => x.ReconciledAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => x.CashierShiftId).IsUnique()
            .HasDatabaseName("UX_CashDrawerReconciliations_CashierShiftId");
    }
}
