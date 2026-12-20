using Branch.Domain.Inventory.Reservations;
using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.Reservations.Persistence;

/// <summary>
/// يضبط حجز المخزون وكميات الوحدات ولقطة التحويل في الفرع.
/// </summary>
public sealed class StockReservationConfiguration : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(EntityTypeBuilder<StockReservation> builder)
    {
        builder.ToTable("StockReservations", "inventory", table =>
        {
            table.HasCheckConstraint("CK_StockReservations_ReservationStatus_Code", "[ReservationStatus] IN (1,2,3,4,5,6)");
            table.HasCheckConstraint("CK_StockReservations_ReleaseReason_Code", "[ReleaseReason] IS NULL OR [ReleaseReason] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_StockReservations_RequestedQuantity_Positive", "[RequestedQuantity] > 0");
            table.HasCheckConstraint("CK_StockReservations_Quantity_Positive", "[Quantity] > 0");
            table.HasCheckConstraint("CK_StockReservations_BaseUnitConversionFactorSnapshot_Positive", "[BaseUnitConversionFactorSnapshot] > 0");
            table.HasCheckConstraint("CK_StockReservations_BaseQuantity_Conversion_Consistent", "[Quantity] = ROUND([RequestedQuantity] * [BaseUnitConversionFactorSnapshot], 3)");
        });
        builder.HasKey(x => x.Id).HasName("PK_StockReservations");
        builder.Property(x => x.Id).HasColumnName("StockReservationId").ValueGeneratedNever();
        builder.Property(x => x.RequestedQuantity).HasPrecision(18, 3);
        builder.Property(x => x.BaseUnitConversionFactorSnapshot).HasPrecision(18, 6);
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.Status).HasColumnName("ReservationStatus").HasConversion<byte>();
        builder.Property(x => x.ReleaseReason).HasConversion<byte?>();
        builder.Property(x => x.ConversionEffectiveFromUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.RequestedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.AcceptedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.ReleasedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasAlternateKey(x => new { x.Id, x.ProductId, x.ProductUnitId }).HasName("AK_StockReservations_Reservation_Product_Unit");
        builder.HasIndex(x => new { x.OnlineOrderReservationId, x.OnlineOrderLineId }).IsUnique();
        builder.HasIndex(x => new { x.OperationId, x.OnlineOrderLineId }).IsUnique();
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany().HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany().HasForeignKey(x => new { x.ProductId, x.RequestedProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(x => x.Allocations).WithOne().HasForeignKey("StockReservationId", "ProductId", "ProductUnitId")
            .HasPrincipalKey(x => new { x.Id, x.ProductId, x.ProductUnitId }).OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Allocations).HasField("_allocations").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يربط تخصيص الحجز بالدفعة المطابقة للمنتج ووحدة المخزون.
/// </summary>
public sealed class StockReservationAllocationConfiguration : IEntityTypeConfiguration<StockReservationAllocation>
{
    public void Configure(EntityTypeBuilder<StockReservationAllocation> builder)
    {
        builder.ToTable("StockReservationAllocations", "inventory", table =>
            table.HasCheckConstraint("CK_StockReservationAllocations_AllocatedQuantity_Positive", "[AllocatedQuantity] > 0"));
        builder.HasKey(x => x.Id).HasName("PK_StockReservationAllocations");
        builder.Property(x => x.Id).HasColumnName("StockReservationAllocationId").ValueGeneratedNever();
        builder.Property<Guid>("StockReservationId").IsRequired();
        builder.Property<Guid>("ProductId").IsRequired();
        builder.Property<Guid>("ProductUnitId").IsRequired();
        builder.Property(x => x.AllocatedQuantity).HasPrecision(18, 3);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasOne<InventoryBatch>().WithMany().HasForeignKey("InventoryBatchId", "ProductId", "ProductUnitId")
            .HasPrincipalKey(nameof(InventoryBatch.Id), nameof(InventoryBatch.ProductId), nameof(InventoryBatch.ProductUnitId)).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.WarehouseLocationId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany().HasForeignKey("ProductId", "ProductUnitId")
            .HasPrincipalKey(nameof(BranchProductUnitProjection.ProductId), nameof(BranchProductUnitProjection.ProductUnitId)).OnDelete(DeleteBehavior.NoAction);
    }
}
