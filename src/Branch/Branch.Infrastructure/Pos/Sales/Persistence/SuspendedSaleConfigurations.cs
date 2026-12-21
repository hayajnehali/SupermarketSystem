using Branch.Domain.Pos.Shifts;
using Branch.Domain.Pos.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Pos.Sales.Persistence;

/// <summary>
/// يضبط سلة البيع المعلّقة وحالتها وعلاقتها بوردية الكاشير وبنودها.
/// </summary>
public sealed class SuspendedSaleConfiguration : IEntityTypeConfiguration<SuspendedSale>
{
    public void Configure(EntityTypeBuilder<SuspendedSale> builder)
    {
        builder.ToTable("SuspendedSales", "sales", table =>
            table.HasCheckConstraint("CK_SuspendedSales_SuspendedStatus_Code", "[SuspendedStatus] IN (1,2,3)"));
        builder.HasKey(x => x.Id).HasName("PK_SuspendedSales");
        builder.Property(x => x.Id).HasColumnName("SuspendedSaleId").ValueGeneratedNever();
        builder.Property(x => x.Status).HasColumnName("SuspendedStatus").HasConversion<byte>();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.SuspendedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.ResumedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasOne<CashierShift>().WithMany().HasForeignKey(x => x.CashierShiftId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("SuspendedSaleId")
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يضبط بند السلة المعلّقة؛ يحفظ المنتج والوحدة والكمية وآخر سعر معروض كمعلومة غير ملزمة.
/// </summary>
public sealed class SuspendedSaleLineConfiguration : IEntityTypeConfiguration<SuspendedSaleLine>
{
    public void Configure(EntityTypeBuilder<SuspendedSaleLine> builder)
    {
        builder.ToTable("SuspendedSaleLines", "sales");
        builder.HasKey(x => x.Id).HasName("PK_SuspendedSaleLines");
        builder.Property(x => x.Id).HasColumnName("SuspendedSaleLineId").ValueGeneratedNever();
        builder.Property<Guid>("SuspendedSaleId").IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.LastDisplayedUnitPrice).HasPrecision(18, 3);
        builder.Property(x => x.AddedAtUtc).HasColumnType("datetime2(3)");
    }
}
