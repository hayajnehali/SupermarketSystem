using Branch.Domain.Inventory.Quarantines;
using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.Quarantines.Persistence;

/// <summary>
/// يضبط كمية العزل وحالتها وروابط الدفعة والموقع المحليين.
/// </summary>
public sealed class InventoryQuarantineConfiguration : IEntityTypeConfiguration<InventoryQuarantine>
{
    public void Configure(EntityTypeBuilder<InventoryQuarantine> builder)
    {
        builder.ToTable("InventoryQuarantines", "inventory", table =>
        {
            table.HasCheckConstraint("CK_InventoryQuarantines_Quantity_Positive", "[Quantity] > 0");
            table.HasCheckConstraint("CK_InventoryQuarantines_QuarantineReason_Code", "[QuarantineReason] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_InventoryQuarantines_QuarantineStatus_Code", "[QuarantineStatus] IN (1,2,3,4)");
        });
        builder.HasKey(x => x.Id).HasName("PK_InventoryQuarantines");
        builder.Property(x => x.Id).HasColumnName("InventoryQuarantineId").ValueGeneratedNever();
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.Reason).HasColumnName("QuarantineReason").HasConversion<byte>();
        builder.Property(x => x.ReasonDescription).HasMaxLength(500);
        builder.Property(x => x.RecordedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.Status).HasColumnName("QuarantineStatus").HasConversion<byte>();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasOne<InventoryBatch>().WithMany().HasForeignKey(x => x.InventoryBatchId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.WarehouseLocationId).OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط طلب الإتلاف الفرعي وأسطر الكميات التابعة له.
/// </summary>
public sealed class InventoryDisposalRequestConfiguration : IEntityTypeConfiguration<InventoryDisposalRequest>
{
    public void Configure(EntityTypeBuilder<InventoryDisposalRequest> builder)
    {
        builder.ToTable("InventoryDisposalRequests", "inventory", table =>
            table.HasCheckConstraint("CK_InventoryDisposalRequests_RequestStatus_Code", "[RequestStatus] IN (1,2,3,4)"));
        builder.HasKey(x => x.Id).HasName("PK_InventoryDisposalRequests");
        builder.Property(x => x.Id).HasColumnName("InventoryDisposalRequestId").ValueGeneratedNever();
        builder.Property(x => x.RequestedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.Status).HasColumnName("RequestStatus").HasConversion<byte>();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("InventoryDisposalRequestId").OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يربط بند طلب الإتلاف بسجل العزل والدفعة المحليين.
/// </summary>
public sealed class InventoryDisposalRequestLineConfiguration : IEntityTypeConfiguration<InventoryDisposalRequestLine>
{
    public void Configure(EntityTypeBuilder<InventoryDisposalRequestLine> builder)
    {
        builder.ToTable("InventoryDisposalRequestLines", "inventory", table =>
            table.HasCheckConstraint("CK_InventoryDisposalRequestLines_RequestedQuantity_Positive", "[RequestedQuantity] > 0"));
        builder.HasKey(x => x.Id).HasName("PK_InventoryDisposalRequestLines");
        builder.Property(x => x.Id).HasColumnName("InventoryDisposalRequestLineId").ValueGeneratedNever();
        builder.Property<Guid>("InventoryDisposalRequestId").IsRequired();
        builder.Property(x => x.RequestedQuantity).HasPrecision(18, 3);
        builder.HasOne<InventoryQuarantine>().WithMany().HasForeignKey(x => x.InventoryQuarantineId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<InventoryBatch>().WithMany().HasForeignKey(x => x.InventoryBatchId).OnDelete(DeleteBehavior.NoAction);
    }
}
