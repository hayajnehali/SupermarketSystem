using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Online.Persistence;

/// <summary>
/// يمثّل إعداد أمر الشراء المعيّن للفرع بقيود المصدر ونوع التنفيذ والحالة وفهارس الرقم والملكية والحالة.
/// </summary>
public sealed class BranchOrderProjectionConfiguration
    : IEntityTypeConfiguration<BranchOrderProjection>
{
    public void Configure(EntityTypeBuilder<BranchOrderProjection> builder)
    {
        builder.ToTable("Orders", "online", table =>
        {
            table.HasCheckConstraint("CK_Orders_SourceType_Code", "[SourceType] IN (1,2,3)");
            table.HasCheckConstraint("CK_Orders_FulfillmentType_Code", "[FulfillmentType] IN (1,2)");
            table.HasCheckConstraint("CK_Orders_OrderStatus_Code",
                "[OrderStatus] IN (1,2,3,4,5,6,7,8,9,10)");
        });
        builder.HasKey(x => x.OrderId).HasName("PK_Orders");
        builder.Property(x => x.OrderId).ValueGeneratedNever();
        builder.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.CustomerId).IsRequired();
        builder.Property(x => x.BranchId).IsRequired();
        builder.Property(x => x.SourceType).IsRequired();
        builder.Property(x => x.FulfillmentType).IsRequired();
        builder.Property(x => x.OrderStatus).IsRequired();
        builder.Property(x => x.CurrencyCode).HasColumnType("char(3)").IsUnicode(false).IsRequired();
        builder.Property(x => x.SubtotalAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.DeliveryFeeAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.LoyaltyRedemptionAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.FinalAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.ConfirmedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        // TD-32I §4: unique order number, the two same-order alternate keys and the two lookup indexes.
        builder.HasIndex(x => x.OrderNumber).IsUnique();
        builder.HasAlternateKey(x => new { x.OrderId, x.BranchId })
            .HasName("AK_Orders_Order_Branch");
        builder.HasAlternateKey(x => new { x.OrderId, x.CustomerId })
            .HasName("AK_Orders_Order_Customer");
        builder.HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });
        builder.HasIndex(x => new { x.BranchId, x.OrderStatus, x.CreatedAtUtc });
    }
}

/// <summary>
/// يمثّل إعداد بند أمر الشراء بالمفتار البديل الذي يثبت ملكية البند للأمر نفسه.
/// </summary>
public sealed class BranchOrderLineProjectionConfiguration
    : IEntityTypeConfiguration<BranchOrderLineProjection>
{
    public void Configure(EntityTypeBuilder<BranchOrderLineProjection> builder)
    {
        builder.ToTable("OrderLines", "online");
        builder.HasKey(x => x.OrderLineId).HasName("PK_OrderLines");
        builder.Property(x => x.OrderLineId).ValueGeneratedNever();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProductUnitId).IsRequired();
        builder.Property(x => x.SKU).HasMaxLength(60).IsRequired();
        builder.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.GrossLineAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.NetLineAmount).HasPrecision(18, 3).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        // TD-22 §3.2: the line is uniquely owned by its order for the same-order projection tuples.
        builder.HasAlternateKey(x => new { x.OrderId, x.OrderLineId })
            .HasName("AK_OrderLines_Order_Line");
    }
}

/// <summary>
/// يمثّل إعداد حجز أمر الشراء بفهارس الأمر والعملية وحالة الحجز مع المفتار البديل للحجز.
/// </summary>
public sealed class BranchOrderReservationProjectionConfiguration
    : IEntityTypeConfiguration<BranchOrderReservationProjection>
{
    public void Configure(EntityTypeBuilder<BranchOrderReservationProjection> builder)
    {
        builder.ToTable("OrderReservations", "online");
        builder.HasKey(x => x.OrderReservationId).HasName("PK_OrderReservations");
        builder.Property(x => x.OrderReservationId).ValueGeneratedNever();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.ReservationStatus).IsRequired();
        builder.Property(x => x.RequestedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.ExpiresAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.PaymentConfirmedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.ReleasedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.ReleaseReason);
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        // TD-32I §4 and TD-22 §4.1: one reservation per order, idempotent operation id, reservation-status lookup.
        builder.HasIndex(x => x.OrderId).IsUnique();
        builder.HasIndex(x => x.OperationId).IsUnique();
        builder.HasAlternateKey(x => new { x.OrderReservationId, x.OrderId })
            .HasName("AK_OrderReservations_Reservation_Order");
        builder.HasIndex(x => new { x.ReservationStatus, x.ExpiresAtUtc });
    }
}

/// <summary>
/// يمثّل إعداد بيانات توصيل أمر الشراء بقيد أمر واحد لكل تفصيلة توصيل دون علاقات خارجية في الفرع.
/// </summary>
public sealed class BranchOrderDeliveryDetailProjectionConfiguration
    : IEntityTypeConfiguration<BranchOrderDeliveryDetailProjection>
{
    public void Configure(EntityTypeBuilder<BranchOrderDeliveryDetailProjection> builder)
    {
        builder.ToTable("OrderDeliveryDetails", "online");
        builder.HasKey(x => x.OrderDeliveryDetailId).HasName("PK_OrderDeliveryDetails");
        builder.Property(x => x.OrderDeliveryDetailId).ValueGeneratedNever();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.DeliveryCityId);
        builder.Property(x => x.DeliveryAreaId);
        builder.Property(x => x.AddressDetails).HasMaxLength(1000);
        builder.Property(x => x.CustomerContactName).HasMaxLength(150);
        builder.Property(x => x.CustomerContactPhone).HasMaxLength(32);
        builder.Property(x => x.DeliveryInstructions).HasMaxLength(500);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        // TD-22 §4.2 / TD-32I §8.1: exactly one delivery detail per order.
        builder.HasIndex(x => x.OrderId).IsUnique();
    }
}
