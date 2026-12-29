using Branch.Domain.Synchronization.SyncCheckpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Synchronization.SyncCheckpoints.Persistence;

/// <summary>
/// يضمن نقطة وصول واحدة لكل مسار واتجاه في الفرع (TD-10).
/// </summary>
public sealed class SyncCheckpointConfiguration : IEntityTypeConfiguration<SyncCheckpoint>
{
    public void Configure(EntityTypeBuilder<SyncCheckpoint> builder)
    {
        builder.Property(x => x.StreamName).HasMaxLength(100);
        builder.HasIndex(x => new { x.Direction, x.BranchId, x.StreamName }).IsUnique();
    }
}
