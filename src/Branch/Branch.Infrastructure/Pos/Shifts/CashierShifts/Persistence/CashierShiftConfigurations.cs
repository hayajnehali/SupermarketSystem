using Branch.Domain.Pos.Shifts.CashierShifts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Pos.Shifts.CashierShifts.Persistence;

/// <summary>
/// يضمن وردية واحدة غير مغلقة لكل كاشير ولكل جهاز، ولا يسمح بتكرار فتح الوردية.
/// </summary>
public sealed class CashierShiftConfiguration : IEntityTypeConfiguration<CashierShift>
{
    private static readonly string NotClosed = $"[{nameof(CashierShift.Status)}] <> {(byte)CashierShiftStatus.Closed}";

    public void Configure(EntityTypeBuilder<CashierShift> builder)
    {
        builder.HasIndex(x => x.CashierEmployeeId).IsUnique().HasFilter(NotClosed);
        builder.HasIndex(x => x.PosDeviceId).IsUnique().HasFilter(NotClosed);
        builder.HasIndex(x => x.CreatedOperationId).IsUnique();
    }
}

/// <summary>
/// يضبط طول السبب ويمنع تسجيل حركة النقد نفسها مرتين.
/// </summary>
public sealed class CashDrawerTransactionConfiguration : IEntityTypeConfiguration<CashDrawerTransaction>
{
    public void Configure(EntityTypeBuilder<CashDrawerTransaction> builder)
    {
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.HasIndex(x => x.OperationId).IsUnique();
    }
}

/// <summary>
/// يضبط طول سبب الفرق.
/// </summary>
public sealed class CashDrawerReconciliationConfiguration : IEntityTypeConfiguration<CashDrawerReconciliation>
{
    public void Configure(EntityTypeBuilder<CashDrawerReconciliation> builder)
        => builder.Property(x => x.DifferenceReason).HasMaxLength(1000);
}
