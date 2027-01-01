using Branch.Domain.Organization.BranchAccessSnapshots;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Organization.AccessSnapshots.Persistence;

/// <summary>
/// يضمن نسخة وصول فعّالة واحدة، ورقم نسخة لا يتكرر.
/// </summary>
public sealed class BranchAccessSnapshotConfiguration : IEntityTypeConfiguration<BranchAccessSnapshot>
{
    public void Configure(EntityTypeBuilder<BranchAccessSnapshot> builder)
    {
        builder.Property(x => x.BranchCode).HasMaxLength(10);
        builder.Property(x => x.TimeZoneId).HasMaxLength(100);
        builder.Property(x => x.PayloadHash).HasMaxLength(64).IsFixedLength().IsUnicode(false);
        builder.HasIndex(x => new { x.BranchId, x.SourceVersion }).IsUnique();
        builder.HasIndex(x => x.IsActive).IsUnique().HasFilter($"[{nameof(BranchAccessSnapshot.IsActive)}] = 1");
    }
}

/// <summary>
/// يضبط أطوال الموظف في نسخة الوصول ويمنع تكراره فيها.
/// </summary>
public sealed class BranchAccessSnapshotEmployeeConfiguration : IEntityTypeConfiguration<BranchAccessSnapshotEmployee>
{
    public void Configure(EntityTypeBuilder<BranchAccessSnapshotEmployee> builder)
    {
        builder.Property(x => x.EmployeeNumber).HasMaxLength(30);
        builder.Property(x => x.DisplayName).HasMaxLength(200);
        builder.HasIndex(x => new { x.BranchAccessSnapshotId, x.EmployeeId }).IsUnique();
    }
}

/// <summary>
/// يضبط طول رمز الصلاحية ويمنع تكرارها للموظف في النسخة نفسها.
/// </summary>
public sealed class BranchAccessSnapshotPermissionConfiguration : IEntityTypeConfiguration<BranchAccessSnapshotPermission>
{
    public void Configure(EntityTypeBuilder<BranchAccessSnapshotPermission> builder)
    {
        builder.Property(x => x.PermissionCode).HasMaxLength(100);
        builder.HasIndex(x => new { x.BranchAccessSnapshotId, x.EmployeeId, x.PermissionCode }).IsUnique();
    }
}

/// <summary>
/// يضبط أطوال الجهاز في نسخة الوصول ويمنع تكراره فيها.
/// </summary>
public sealed class BranchAccessSnapshotDeviceConfiguration : IEntityTypeConfiguration<BranchAccessSnapshotDevice>
{
    public void Configure(EntityTypeBuilder<BranchAccessSnapshotDevice> builder)
    {
        builder.Property(x => x.DeviceCode).HasMaxLength(50);
        builder.Property(x => x.CredentialThumbprint).HasMaxLength(128);
        builder.HasIndex(x => new { x.BranchAccessSnapshotId, x.DeviceId }).IsUnique();
    }
}
