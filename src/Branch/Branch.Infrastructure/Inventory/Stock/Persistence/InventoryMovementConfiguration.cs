using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.Stock.Persistence;

/// <summary>
/// يضبط سجل حركة المخزون غير القابل للتعديل وعلاقته بخطوط الأثر المخزني.
/// </summary>
public sealed class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> builder)
    {
        builder.ToTable("InventoryMovements", "inventory", table =>
            table.HasCheckConstraint(
                "CK_InventoryMovements_MovementType_Code",
                "[MovementType] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12)"));

        builder.HasKey(x => x.Id).HasName("PK_InventoryMovements");
        builder.Property(x => x.Id).HasColumnName("InventoryMovementId").ValueGeneratedNever();
        builder.Property(x => x.MovementNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Type).HasColumnName("MovementType").HasConversion<byte>().IsRequired();
        builder.Property(x => x.SourceTransactionType).HasMaxLength(80).IsRequired();
        builder.Property(x => x.SourceTransactionId).IsRequired();
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property(x => x.OccurredAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.RecordedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.ActorEmployeeId).IsRequired();
        builder.Property(x => x.DeviceId);
        builder.Property(x => x.ReasonCode).HasMaxLength(50);
        builder.Property(x => x.ReasonDescription).HasMaxLength(500);
        builder.Property(x => x.CorrelationId).IsRequired();
        builder.Property(x => x.ReversesInventoryMovementId);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.ReversesInventoryMovementId).IsUnique()
            .HasFilter("[ReversesInventoryMovementId] IS NOT NULL");
        builder.HasOne<InventoryMovement>().WithMany().HasForeignKey(x => x.ReversesInventoryMovementId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("InventoryMovementId")
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Lines).HasField("_lines")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
