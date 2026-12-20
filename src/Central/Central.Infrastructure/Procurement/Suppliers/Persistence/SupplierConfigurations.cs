using Central.Domain.Procurement;
using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Procurement.Suppliers.Persistence;

/// <summary>
/// يضبط تخزين المورد المركزي ومجموعاته التابعة وحدود حالته.
/// </summary>
public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers", "procurement", table =>
        {
            table.HasCheckConstraint("CK_Suppliers_SupplierStatus_Code", "[SupplierStatus] IN (1,2,3)");
            table.HasCheckConstraint("CK_Suppliers_SuspensionReason_Required", "[SupplierStatus] <> 3 OR NULLIF(LTRIM(RTRIM([SuspensionReason])), N'') IS NOT NULL");
            table.HasCheckConstraint("CK_Suppliers_ApprovalActorTimestamp_Paired", "([ApprovedAtUtc] IS NULL AND [ApprovedByUserId] IS NULL) OR ([ApprovedAtUtc] IS NOT NULL AND [ApprovedByUserId] IS NOT NULL)");
            table.HasCheckConstraint("CK_Suppliers_SuspensionActorTimestamp_Paired", "([SuspendedAtUtc] IS NULL AND [SuspendedByUserId] IS NULL) OR ([SuspendedAtUtc] IS NOT NULL AND [SuspendedByUserId] IS NOT NULL)");
        });
        builder.HasKey(x => x.Id).HasName("PK_Suppliers");
        builder.Property(x => x.Id).HasColumnName("SupplierId").ValueGeneratedNever();
        builder.Property(x => x.SupplierCode).HasMaxLength(40).UseCollation("Latin1_General_100_BIN2").IsRequired();
        builder.HasIndex(x => x.SupplierCode).IsUnique().HasDatabaseName("UX_Suppliers_SupplierCode");
        builder.Property(x => x.LegalName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ContactEmail).HasMaxLength(254);
        builder.Property(x => x.ContactPhone).HasMaxLength(32);
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.Status).HasColumnName("SupplierStatus").HasConversion<byte>().IsRequired();
        builder.Property(x => x.ApprovedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.SuspendedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.SuspensionReason).HasMaxLength(500);
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<Guid>("CreatedByUserId").IsRequired();
        builder.Property<DateTime?>("UpdatedAtUtc").HasColumnType("datetime2(3)");
        builder.Property<Guid?>("UpdatedByUserId");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasMany(x => x.Contacts).WithOne().HasForeignKey("SupplierId").OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(x => x.ProductTerms).WithOne().HasForeignKey("SupplierId").OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(x => x.ProductPrices).WithOne().HasForeignKey("SupplierId").OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(x => x.ProductIdentifiers).WithOne().HasForeignKey("SupplierId").OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(x => x.ReturnTerms).WithOne().HasForeignKey("SupplierId").OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Contacts).HasField("_contacts").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.ProductTerms).HasField("_productTerms").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.ProductPrices).HasField("_productPrices").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.ProductIdentifiers).HasField("_productIdentifiers").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.ReturnTerms).HasField("_returnTerms").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يضبط جهات اتصال المورد وفهرس جهة الاتصال الأساسية.
/// </summary>
public sealed class SupplierContactConfiguration : IEntityTypeConfiguration<SupplierContact>
{
    public void Configure(EntityTypeBuilder<SupplierContact> builder)
    {
        builder.ToTable("SupplierContacts", "procurement");
        builder.HasKey(x => x.Id).HasName("PK_SupplierContacts");
        builder.Property(x => x.Id).HasColumnName("SupplierContactId").ValueGeneratedNever();
        builder.Property<Guid>("SupplierId").IsRequired();
        builder.Property(x => x.ContactName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Position).HasMaxLength(100);
        builder.Property(x => x.Phone).HasMaxLength(32);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("SupplierId", nameof(SupplierContact.IsActive));
        builder.HasIndex("SupplierId").IsUnique().HasFilter("[IsActive] = 1 AND [IsPrimary] = 1");
    }
}

/// <summary>
/// يضبط شروط المورد والمنتج المؤرخة وحمولة الشروط المعتمدة.
/// </summary>
public sealed class SupplierProductTermsConfiguration : IEntityTypeConfiguration<SupplierProductTerms>
{
    public void Configure(EntityTypeBuilder<SupplierProductTerms> builder)
    {
        builder.ToTable("SupplierProductTerms", "procurement", table =>
        {
            table.HasCheckConstraint("CK_SupplierProductTerms_EffectivePeriod_Valid", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
            table.HasCheckConstraint("CK_SupplierProductTerms_TermsPayload_Json", "[TermsPayload] IS NULL OR ISJSON([TermsPayload], OBJECT) = 1");
            table.HasCheckConstraint("CK_SupplierProductTerms_TermsPayload_Size", "[TermsPayload] IS NULL OR DATALENGTH([TermsPayload]) <= 32768");
        });
        builder.HasKey(x => x.Id).HasName("PK_SupplierProductTerms");
        builder.Property(x => x.Id).HasColumnName("SupplierProductTermId").ValueGeneratedNever();
        builder.Property<Guid>("SupplierId").IsRequired();
        builder.Property(x => x.EffectiveFromUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.EffectiveToUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.TermsPayload).HasColumnType("nvarchar(max)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("SupplierId", nameof(SupplierProductTerms.ProductId), nameof(SupplierProductTerms.EffectiveFromUtc));
        builder.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط أسعار المورد المؤرخة وعلاقة الوحدة بالمنتج.
/// </summary>
public sealed class SupplierProductPriceConfiguration : IEntityTypeConfiguration<SupplierProductPrice>
{
    public void Configure(EntityTypeBuilder<SupplierProductPrice> builder)
    {
        builder.ToTable("SupplierProductPrices", "procurement", table =>
        {
            table.HasCheckConstraint("CK_SupplierProductPrices_UnitPurchasePrice_NonNegative", "[UnitPurchasePrice] >= 0");
            table.HasCheckConstraint("CK_SupplierProductPrices_EffectivePeriod_Valid", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
        });
        builder.HasKey(x => x.Id).HasName("PK_SupplierProductPrices");
        builder.Property(x => x.Id).HasColumnName("SupplierProductPriceId").ValueGeneratedNever();
        builder.Property<Guid>("SupplierId").IsRequired();
        builder.Property(x => x.CurrencyCode).HasColumnType("char(3)").IsUnicode(false).IsRequired();
        builder.Property(x => x.UnitPurchasePrice).HasPrecision(18, 3);
        builder.Property(x => x.EffectiveFromUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.EffectiveToUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("SupplierId", nameof(SupplierProductPrice.ProductId), nameof(SupplierProductPrice.ProductUnitId), nameof(SupplierProductPrice.EffectiveFromUtc)).IsUnique();
        builder.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ProductUnit>().WithMany().HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey("ProductId", nameof(ProductUnit.Id)).OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط معرفات المورد ويحفظ تفردها ضمن المورد.
/// </summary>
public sealed class SupplierProductIdentifierConfiguration : IEntityTypeConfiguration<SupplierProductIdentifier>
{
    public void Configure(EntityTypeBuilder<SupplierProductIdentifier> builder)
    {
        builder.ToTable("SupplierProductIdentifiers", "procurement", table =>
            table.HasCheckConstraint("CK_SupplierProductIdentifiers_AtLeastOneIdentifier", "NULLIF([SupplierProductCode], N'') IS NOT NULL OR NULLIF([SupplierBarcode], N'') IS NOT NULL"));
        builder.HasKey(x => x.Id).HasName("PK_SupplierProductIdentifiers");
        builder.Property(x => x.Id).HasColumnName("SupplierProductIdentifierId").ValueGeneratedNever();
        builder.Property<Guid>("SupplierId").IsRequired();
        builder.Property(x => x.SupplierProductCode).HasMaxLength(80);
        builder.Property(x => x.SupplierBarcode).HasMaxLength(64);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("SupplierId", nameof(SupplierProductIdentifier.SupplierProductCode)).IsUnique().HasFilter("[SupplierProductCode] IS NOT NULL");
        builder.HasIndex("SupplierId", nameof(SupplierProductIdentifier.SupplierBarcode)).IsUnique().HasFilter("[SupplierBarcode] IS NOT NULL");
        builder.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ProductUnit>().WithMany().HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey("ProductId", nameof(ProductUnit.Id)).OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط نسخ شروط إرجاع المورد وفتراتها وحقولها.
/// </summary>
public sealed class SupplierReturnTermsConfiguration : IEntityTypeConfiguration<SupplierReturnTerms>
{
    public void Configure(EntityTypeBuilder<SupplierReturnTerms> builder)
    {
        builder.ToTable("SupplierReturnTerms", "procurement", table =>
        {
            table.HasCheckConstraint("CK_SupplierReturnTerms_Version_Positive", "[Version] > 0");
            table.HasCheckConstraint("CK_SupplierReturnTerms_ReturnWindowDays_NonNegative", "[ReturnWindowDays] IS NULL OR [ReturnWindowDays] >= 0");
            table.HasCheckConstraint("CK_SupplierReturnTerms_EffectivePeriod_Valid", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
            table.HasCheckConstraint("CK_SupplierReturnTerms_AcceptedReasons_Json", "[AcceptedReasons] IS NULL OR ISJSON([AcceptedReasons], OBJECT) = 1");
            table.HasCheckConstraint("CK_SupplierReturnTerms_AcceptedReasons_Size", "[AcceptedReasons] IS NULL OR DATALENGTH([AcceptedReasons]) <= 16384");
            table.HasCheckConstraint("CK_SupplierReturnTerms_TransportCostResponsibility_Code", "[TransportCostResponsibility] IS NULL OR [TransportCostResponsibility] IN (1,2,3)");
            table.HasCheckConstraint("CK_SupplierReturnTerms_CompensationMethod_Code", "[CompensationMethod] IS NULL OR [CompensationMethod] IN (1,2,3,4)");
        });
        builder.HasKey(x => x.Id).HasName("PK_SupplierReturnTerms");
        builder.Property(x => x.Id).HasColumnName("SupplierReturnTermId").ValueGeneratedNever();
        builder.Property<Guid>("SupplierId").IsRequired();
        builder.Property(x => x.AcceptedReasons).HasColumnType("nvarchar(max)");
        builder.Property(x => x.GoodsConditionRequirements).HasMaxLength(1000);
        builder.Property(x => x.PackagingRequirements).HasMaxLength(1000);
        builder.Property(x => x.ExpiryRequirements).HasMaxLength(1000);
        builder.Property(x => x.TransportCostResponsibility).HasConversion<byte?>();
        builder.Property(x => x.CompensationMethod).HasConversion<byte?>();
        builder.Property(x => x.EffectiveFromUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.EffectiveToUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.RecordedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("SupplierId", nameof(SupplierReturnTerms.Version)).IsUnique().HasDatabaseName("UX_SupplierReturnTerms_SupplierId_Version");
        builder.HasIndex("SupplierId", nameof(SupplierReturnTerms.EffectiveFromUtc)).IsDescending(false, true);
    }
}
