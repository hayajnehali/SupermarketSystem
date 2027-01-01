using Central.Domain.Organization.Branches;
using Central.Domain.Sales.BranchCashierShifts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Sales.BranchCashierShifts.Persistence;

/// <summary>
/// يمنع تكرار وردية الفرع في المركز، ويضيف فهرس قائمة المراجعة.
/// </summary>
public sealed class BranchCashierShiftConfiguration : IEntityTypeConfiguration<BranchCashierShift>
{
    public void Configure(EntityTypeBuilder<BranchCashierShift> builder)
    {
        builder.Property(x => x.DifferenceReason).HasMaxLength(1000);
        builder.HasIndex(x => x.CashierShiftId).IsUnique();
        builder.HasIndex(x => new { x.ReviewStatus, x.CountedAtUtc });
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId);
    }
}

/// <summary>
/// يضبط طول سبب حركة النقد.
/// </summary>
public sealed class BranchCashMovementConfiguration : IEntityTypeConfiguration<BranchCashMovement>
{
    public void Configure(EntityTypeBuilder<BranchCashMovement> builder) => builder.Property(x => x.Reason).HasMaxLength(500);
}

/// <summary>
/// يضبط طول ملاحظة المراجعة.
/// </summary>
public sealed class CashDifferenceReviewStepConfiguration : IEntityTypeConfiguration<CashDifferenceReviewStep>
{
    public void Configure(EntityTypeBuilder<CashDifferenceReviewStep> builder) => builder.Property(x => x.Note).HasMaxLength(1000);
}
