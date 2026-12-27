using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.EmployeeSessions;
using Central.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Organization.EmployeeSessions.Persistence;

/// <summary>
/// يربط الجلسة بالموظف وحسابه وفرعها الفعّال.
/// </summary>
public sealed class EmployeeSessionConfiguration : IEntityTypeConfiguration<EmployeeSession>
{
    public void Configure(EntityTypeBuilder<EmployeeSession> builder)
    {
        builder.Property(x => x.RevocationReason).HasMaxLength(300);
        builder.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.IdentityUserId);
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.ActiveBranchId);
    }
}
