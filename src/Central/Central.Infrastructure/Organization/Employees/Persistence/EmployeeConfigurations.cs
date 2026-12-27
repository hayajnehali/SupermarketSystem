using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.Permissions;
using Central.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Organization.Employees.Persistence;

/// <summary>
/// يضبط أطوال ملف الموظف وتفرّد رقمه، ويربطه بحساب دخول واحد.
/// </summary>
public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.Property(x => x.EmployeeNumber).HasMaxLength(30);
        builder.Property(x => x.FullName).HasMaxLength(200);
        builder.Property(x => x.Phone).HasMaxLength(32);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.HasIndex(x => x.EmployeeNumber).IsUnique();
        builder.HasOne<User>().WithOne().HasForeignKey<Employee>(x => x.UserId);
    }
}

/// <summary>
/// يضبط تفرّد بداية تعيين الموظف في الفرع.
/// </summary>
public sealed class EmployeeBranchAssignmentConfiguration : IEntityTypeConfiguration<EmployeeBranchAssignment>
{
    public void Configure(EntityTypeBuilder<EmployeeBranchAssignment> builder)
    {
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.HasIndex(x => new { x.EmployeeId, x.BranchId, x.EffectiveFromUtc }).IsUnique();
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId);
    }
}

/// <summary>
/// يضبط قرار منح الصلاحية أو سحبها ويربطه بالصلاحية.
/// </summary>
public sealed class EmployeePermissionGrantConfiguration : IEntityTypeConfiguration<EmployeePermissionGrant>
{
    public void Configure(EntityTypeBuilder<EmployeePermissionGrant> builder)
    {
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionId);
    }
}
