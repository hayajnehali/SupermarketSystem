using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Alerts.Persistence;

/// <summary>
/// يمثّل إعداد حدث التنبيه في الفرع بقيود الأهمية والحالة والفهرس الفريد لمفتاح المصدر.
/// </summary>
public sealed class BranchAlertEventProjectionConfiguration
    : IEntityTypeConfiguration<BranchAlertEventProjection>
{
    public void Configure(EntityTypeBuilder<BranchAlertEventProjection> builder)
    {
        builder.ToTable("AlertEvents", "alerts", table =>
        {
            table.HasCheckConstraint("CK_AlertEvents_ImportanceSnapshot_Code",
                "[ImportanceSnapshot] IN (1,2,3,4,5)");
            table.HasCheckConstraint("CK_AlertEvents_AlertStatus_Code",
                "[AlertStatus] IN (1,2,3,4,5)");
        });
        builder.HasKey(x => x.AlertEventId).HasName("PK_AlertEvents");
        builder.Property(x => x.AlertEventId).ValueGeneratedNever();
        builder.Property(x => x.EventKey).IsRequired();
        builder.Property(x => x.AlertDefinitionId).IsRequired();
        builder.Property(x => x.SourceEntityType).HasMaxLength(80).IsRequired();
        builder.Property(x => x.SourceEntityId);
        builder.Property(x => x.BranchId);
        builder.Property(x => x.ImportanceSnapshot).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1500).IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.AlertStatus).IsRequired();
        builder.Property(x => x.CorrelationId).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.EventKey).IsUnique().HasDatabaseName("UX_AlertEvents_EventKey");
    }
}
