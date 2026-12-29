using Branch.Domain.Organization.BranchAccessSnapshots;
using Branch.Domain.Organization.BranchEmployeeSessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Organization.EmployeeSessions.Persistence;

/// <summary>
/// يضبط طول سبب الإنهاء وعلاقة الجلسة بنسخة الوصول الفعّالة.
/// </summary>
public sealed class BranchEmployeeSessionConfiguration : IEntityTypeConfiguration<BranchEmployeeSession>
{
    public void Configure(EntityTypeBuilder<BranchEmployeeSession> builder)
    {
        builder.Property(x => x.RevocationReason).HasMaxLength(300);
        builder.HasOne<BranchAccessSnapshot>().WithMany().HasForeignKey(x => x.BranchAccessSnapshotId);
    }
}
