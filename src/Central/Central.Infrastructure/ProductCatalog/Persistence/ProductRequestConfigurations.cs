using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط طلب المنتج المركزي وخطوطه وقراراته.
/// </summary>
public sealed class ProductRequestConfiguration : IEntityTypeConfiguration<ProductRequest>
{
    public void Configure(EntityTypeBuilder<ProductRequest> builder)
    {
        builder.ToTable("ProductRequests", "catalog", table =>
            table.HasCheckConstraint("CK_ProductRequests_RequestStatus_Code", "[RequestStatus] IN (1,2,3,4,5)"));
        builder.HasKey(x => x.Id).HasName("PK_ProductRequests");
        builder.Property(x => x.Id).HasColumnName("ProductRequestId").ValueGeneratedNever();
        builder.Property(x => x.SubmittedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.ReceivedAtCentralUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.RequestReason).HasMaxLength(500);
        builder.Property(x => x.Status).HasColumnName("RequestStatus").HasConversion<byte>().IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("ProductRequestId").OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(x => x.Decisions).WithOne().HasForeignKey("ProductRequestId").OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Decisions).HasField("_decisions").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يضبط بيانات الاقتراح الثنائية اللغة في بند الطلب.
/// </summary>
public sealed class ProductRequestLineConfiguration : IEntityTypeConfiguration<ProductRequestLine>
{
    public void Configure(EntityTypeBuilder<ProductRequestLine> builder)
    {
        builder.ToTable("ProductRequestLines", "catalog", table =>
        {
            Pair(table, "ProposedDescription");
            Pair(table, "ProposedBrandName");
            Pair(table, "ProposedUnitDescription");
            table.HasCheckConstraint("CK_ProductRequestLines_ProposedAdditionalInfo_Json", "[ProposedAdditionalInfo] IS NULL OR ISJSON([ProposedAdditionalInfo], OBJECT) = 1");
            table.HasCheckConstraint("CK_ProductRequestLines_ProposedAdditionalInfo_Size", "[ProposedAdditionalInfo] IS NULL OR DATALENGTH([ProposedAdditionalInfo]) <= 16384");
        });
        builder.HasKey(x => x.Id).HasName("PK_ProductRequestLines");
        builder.Property(x => x.Id).HasColumnName("ProductRequestLineId").ValueGeneratedNever();
        builder.Property<Guid>("ProductRequestId").IsRequired();
        builder.Property(x => x.ProposedSku).HasColumnName("ProposedSKU").HasMaxLength(60);
        builder.Property(x => x.ProposedNameAr).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ProposedNameEn).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ProposedDescriptionAr).HasMaxLength(2000);
        builder.Property(x => x.ProposedDescriptionEn).HasMaxLength(2000);
        builder.Property(x => x.ProposedBrandNameAr).HasMaxLength(150);
        builder.Property(x => x.ProposedBrandNameEn).HasMaxLength(150);
        builder.Property(x => x.ProposedCountryCode).HasColumnType("char(2)").IsUnicode(false);
        builder.Property(x => x.ProposedUnitDescriptionAr).HasMaxLength(300);
        builder.Property(x => x.ProposedUnitDescriptionEn).HasMaxLength(300);
        builder.Property(x => x.ProposedAdditionalInfo).HasColumnType("nvarchar(max)");
        builder.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.ProposedCategoryId).OnDelete(DeleteBehavior.NoAction);
    }

    private static void Pair(Microsoft.EntityFrameworkCore.Metadata.Builders.TableBuilder<ProductRequestLine> table, string name) =>
        table.HasCheckConstraint($"CK_ProductRequestLines_{name}_Pair", $"([{name}Ar] IS NULL AND [{name}En] IS NULL) OR ([{name}Ar] IS NOT NULL AND [{name}En] IS NOT NULL)");
}

/// <summary>
/// يضبط سجل قرارات طلب المنتج المركزي.
/// </summary>
public sealed class ProductRequestDecisionConfiguration : IEntityTypeConfiguration<ProductRequestDecision>
{
    public void Configure(EntityTypeBuilder<ProductRequestDecision> builder)
    {
        builder.ToTable("ProductRequestDecisions", "catalog", table =>
            table.HasCheckConstraint("CK_ProductRequestDecisions_Decision_Code", "[Decision] IN (1,2,3)"));
        builder.HasKey(x => x.Id).HasName("PK_ProductRequestDecisions");
        builder.Property(x => x.Id).HasColumnName("ProductRequestDecisionId").ValueGeneratedNever();
        builder.Property<Guid>("ProductRequestId").IsRequired();
        builder.Property(x => x.Decision).HasConversion<byte>();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.DecidedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
    }
}
