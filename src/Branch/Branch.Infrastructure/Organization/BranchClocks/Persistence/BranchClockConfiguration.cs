using Branch.Domain.Organization.BranchClocks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Organization.BranchClocks.Persistence;

/// <summary>
/// يضمن سجل وقت واحد للفرع.
/// </summary>
public sealed class BranchClockConfiguration : IEntityTypeConfiguration<BranchClock>
{
    public void Configure(EntityTypeBuilder<BranchClock> builder)
        => builder.HasIndex(x => x.BranchId).IsUnique();
}
