using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لقيود F-42-02 السبعة عشر على Central وBranch.
/// DDL معزول لإثبات predicates وكتالوج القيود، وليس نشر مخطط الإنتاج أو EF Core أو migrations.
/// </summary>
public sealed class ProductCatalogRowLocalCheckContractTests
{
    [Fact]
    public async Task All_seventeen_product_catalog_checks_are_enabled_trusted_and_reject_invalid_rows_on_both_databases()
    {
        await using var central = await CreateAsync("CentralF42CatalogChecks");
        await using var branch = await CreateAsync("BranchF42CatalogChecks");

        foreach (var database in new[] { central, branch })
        {
            var catalog = await database.QueryAsync("""
                SELECT name, is_disabled, is_not_trusted
                FROM sys.check_constraints
                WHERE name LIKE 'CK_ProductCategories_%'
                   OR name LIKE 'CK_ProductBranchAvailability_%'
                   OR name LIKE 'CK_ProductUnits_%'
                   OR name LIKE 'CK_ProductAttributeDefinitions_%'
                   OR name LIKE 'CK_ProductAttributes_%'
                   OR name LIKE 'CK_ProductMedia_%'
                   OR name LIKE 'CK_Products_Description_Pair'
                   OR name LIKE 'CK_Brands_Description_Pair'
                   OR name LIKE 'CK_ProductRequestLines_Proposed%_Pair'
                ORDER BY name;
                """);

            Assert.Equal(17, catalog.Count);
            Assert.All(catalog, row =>
            {
                Assert.False(Convert.ToBoolean(row["is_disabled"]), $"{row["name"]} must be enabled.");
                Assert.False(Convert.ToBoolean(row["is_not_trusted"]), $"{row["name"]} must be trusted.");
            });

            await database.ExecuteAsync("""
                INSERT catalog.ProductCategories
                  (ProductCategoryId, ParentCategoryId, DisplayOrder, DescriptionAr, DescriptionEn)
                VALUES ('41000000-0000-0000-0000-000000000001', NULL, 0, N'وصف', N'Description');
                INSERT catalog.ProductBranchAvailability
                  (ProductBranchAvailabilityId, EffectiveFromUtc, EffectiveToUtc)
                VALUES ('42000000-0000-0000-0000-000000000001', '2026-01-01', '2027-01-01');
                INSERT catalog.ProductUnits(ProductUnitId, QuantityPrecision)
                VALUES ('43000000-0000-0000-0000-000000000001', 3);
                INSERT catalog.ProductAttributeDefinitions
                  (ProductAttributeDefinitionId, DisplayOrder, DescriptionAr, DescriptionEn, UnitLabelAr, UnitLabelEn)
                VALUES ('44000000-0000-0000-0000-000000000001', 0, N'وصف', N'Description', N'كغ', N'kg');
                INSERT catalog.ProductAttributes
                  (ProductAttributeId, DisplayOrder, TextValueAr, TextValueEn, NumberValue, BooleanValue, DateValue)
                VALUES ('45000000-0000-0000-0000-000000000001', 0, N'قيمة', N'Value', NULL, NULL, NULL);
                INSERT catalog.ProductMedia(ProductMediaId, SizeBytes, AltTextAr, AltTextEn)
                VALUES ('46000000-0000-0000-0000-000000000001', 1, N'صورة', N'Image');
                INSERT catalog.Products(ProductId, DescriptionAr, DescriptionEn)
                VALUES ('47000000-0000-0000-0000-000000000001', N'وصف', N'Description');
                INSERT catalog.Brands(BrandId, DescriptionAr, DescriptionEn)
                VALUES ('48000000-0000-0000-0000-000000000001', N'وصف', N'Description');
                INSERT catalog.ProductRequestLines
                  (ProductRequestLineId, ProposedDescriptionAr, ProposedDescriptionEn,
                   ProposedBrandNameAr, ProposedBrandNameEn, ProposedUnitDescriptionAr, ProposedUnitDescriptionEn)
                VALUES ('49000000-0000-0000-0000-000000000001',
                        N'وصف', N'Description', N'علامة', N'Brand', N'وحدة', N'Unit');
                """);

            await AssertViolationAsync(database, """
                INSERT catalog.ProductCategories(ProductCategoryId, ParentCategoryId, DisplayOrder)
                VALUES ('41000000-0000-0000-0000-000000000011', NULL, -1);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductCategories(ProductCategoryId, ParentCategoryId, DisplayOrder)
                VALUES ('41000000-0000-0000-0000-000000000012',
                       '41000000-0000-0000-0000-000000000012', 0);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductCategories(ProductCategoryId, DescriptionAr, DescriptionEn)
                VALUES ('41000000-0000-0000-0000-000000000013', N'وصف', NULL);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductBranchAvailability(ProductBranchAvailabilityId,EffectiveFromUtc,EffectiveToUtc)
                VALUES ('42000000-0000-0000-0000-000000000011','2026-02-01','2026-01-01');
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductUnits(ProductUnitId,QuantityPrecision)
                VALUES ('43000000-0000-0000-0000-000000000011',4);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductAttributeDefinitions(ProductAttributeDefinitionId,DisplayOrder)
                VALUES ('44000000-0000-0000-0000-000000000011',-1);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductAttributeDefinitions(ProductAttributeDefinitionId,DescriptionAr,DescriptionEn)
                VALUES ('44000000-0000-0000-0000-000000000012',N'وصف',NULL);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductAttributeDefinitions(ProductAttributeDefinitionId,UnitLabelAr,UnitLabelEn)
                VALUES ('44000000-0000-0000-0000-000000000013',N'كغ',NULL);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductAttributes(ProductAttributeId,DisplayOrder)
                VALUES ('45000000-0000-0000-0000-000000000011',-1);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductAttributes(ProductAttributeId,NumberValue,BooleanValue)
                VALUES ('45000000-0000-0000-0000-000000000012',1,1);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductMedia(ProductMediaId,SizeBytes)
                VALUES ('46000000-0000-0000-0000-000000000011',0);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductMedia(ProductMediaId,SizeBytes,AltTextAr,AltTextEn)
                VALUES ('46000000-0000-0000-0000-000000000012',1,N'صورة',NULL);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.Products(ProductId,DescriptionAr,DescriptionEn)
                VALUES ('47000000-0000-0000-0000-000000000011',N'وصف',NULL);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.Brands(BrandId,DescriptionAr,DescriptionEn)
                VALUES ('48000000-0000-0000-0000-000000000011',N'علامة',NULL);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductRequestLines(ProductRequestLineId,ProposedDescriptionAr,ProposedDescriptionEn)
                VALUES ('49000000-0000-0000-0000-000000000011',N'وصف',NULL);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductRequestLines(ProductRequestLineId,ProposedBrandNameAr,ProposedBrandNameEn)
                VALUES ('49000000-0000-0000-0000-000000000012',N'علامة',NULL);
                """);
            await AssertViolationAsync(database, """
                INSERT catalog.ProductRequestLines(ProductRequestLineId,ProposedUnitDescriptionAr,ProposedUnitDescriptionEn)
                VALUES ('49000000-0000-0000-0000-000000000013',N'وحدة',NULL);
                """);
        }
    }

    private static async Task<SqlServer2025TestDatabase> CreateAsync(string name)
    {
        var database = await SqlServer2025TestDatabase.CreateAsync(name);
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA catalog;");
        await database.ExecuteAsync(Schema);
        return database;
    }

    private static async Task AssertViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private const string Schema = """
        CREATE TABLE catalog.ProductCategories(
          ProductCategoryId uniqueidentifier NOT NULL PRIMARY KEY,
          ParentCategoryId uniqueidentifier NULL, DisplayOrder int NOT NULL DEFAULT 0,
          DescriptionAr nvarchar(200) NULL, DescriptionEn nvarchar(200) NULL,
          CONSTRAINT CK_ProductCategories_DisplayOrder_NonNegative CHECK(DisplayOrder >= 0),
          CONSTRAINT CK_ProductCategories_DifferentParent CHECK(ParentCategoryId <> ProductCategoryId),
          CONSTRAINT CK_ProductCategories_Description_Pair CHECK((DescriptionAr IS NULL AND DescriptionEn IS NULL) OR (DescriptionAr IS NOT NULL AND DescriptionEn IS NOT NULL)));
        CREATE TABLE catalog.ProductBranchAvailability(
          ProductBranchAvailabilityId uniqueidentifier NOT NULL PRIMARY KEY,
          EffectiveFromUtc datetime2(3) NOT NULL, EffectiveToUtc datetime2(3) NULL,
          CONSTRAINT CK_ProductBranchAvailability_EffectivePeriod_Valid CHECK(EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc));
        CREATE TABLE catalog.ProductUnits(
          ProductUnitId uniqueidentifier NOT NULL PRIMARY KEY, QuantityPrecision tinyint NOT NULL,
          CONSTRAINT CK_ProductUnits_QuantityPrecision_Valid CHECK(QuantityPrecision BETWEEN 0 AND 3));
        CREATE TABLE catalog.ProductAttributeDefinitions(
          ProductAttributeDefinitionId uniqueidentifier NOT NULL PRIMARY KEY, DisplayOrder int NOT NULL DEFAULT 0,
          DescriptionAr nvarchar(200) NULL, DescriptionEn nvarchar(200) NULL,
          UnitLabelAr nvarchar(50) NULL, UnitLabelEn nvarchar(50) NULL,
          CONSTRAINT CK_ProductAttributeDefinitions_DisplayOrder_NonNegative CHECK(DisplayOrder >= 0),
          CONSTRAINT CK_ProductAttributeDefinitions_Description_Pair CHECK((DescriptionAr IS NULL AND DescriptionEn IS NULL) OR (DescriptionAr IS NOT NULL AND DescriptionEn IS NOT NULL)),
          CONSTRAINT CK_ProductAttributeDefinitions_UnitLabel_Pair CHECK((UnitLabelAr IS NULL AND UnitLabelEn IS NULL) OR (UnitLabelAr IS NOT NULL AND UnitLabelEn IS NOT NULL)));
        CREATE TABLE catalog.ProductAttributes(
          ProductAttributeId uniqueidentifier NOT NULL PRIMARY KEY, DisplayOrder int NOT NULL DEFAULT 0,
          TextValueAr nvarchar(500) NULL, TextValueEn nvarchar(500) NULL,
          NumberValue decimal(18,3) NULL, BooleanValue bit NULL, DateValue date NULL,
          CONSTRAINT CK_ProductAttributes_DisplayOrder_NonNegative CHECK(DisplayOrder >= 0),
          CONSTRAINT CK_ProductAttributes_ValueGroup_ExactlyOne CHECK(
            (TextValueAr IS NOT NULL AND TextValueEn IS NOT NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NULL)
            OR (TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NOT NULL AND BooleanValue IS NULL AND DateValue IS NULL)
            OR (TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NOT NULL AND DateValue IS NULL)
            OR (TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NOT NULL)));
        CREATE TABLE catalog.ProductMedia(
          ProductMediaId uniqueidentifier NOT NULL PRIMARY KEY, SizeBytes bigint NOT NULL,
          AltTextAr nvarchar(200) NULL, AltTextEn nvarchar(200) NULL,
          CONSTRAINT CK_ProductMedia_SizeBytes_Positive CHECK(SizeBytes > 0),
          CONSTRAINT CK_ProductMedia_AltText_Pair CHECK((AltTextAr IS NULL AND AltTextEn IS NULL) OR (AltTextAr IS NOT NULL AND AltTextEn IS NOT NULL)));
        CREATE TABLE catalog.Products(
          ProductId uniqueidentifier NOT NULL PRIMARY KEY,
          DescriptionAr nvarchar(200) NULL, DescriptionEn nvarchar(200) NULL,
          CONSTRAINT CK_Products_Description_Pair CHECK((DescriptionAr IS NULL AND DescriptionEn IS NULL) OR (DescriptionAr IS NOT NULL AND DescriptionEn IS NOT NULL)));
        CREATE TABLE catalog.Brands(
          BrandId uniqueidentifier NOT NULL PRIMARY KEY,
          DescriptionAr nvarchar(200) NULL, DescriptionEn nvarchar(200) NULL,
          CONSTRAINT CK_Brands_Description_Pair CHECK((DescriptionAr IS NULL AND DescriptionEn IS NULL) OR (DescriptionAr IS NOT NULL AND DescriptionEn IS NOT NULL)));
        CREATE TABLE catalog.ProductRequestLines(
          ProductRequestLineId uniqueidentifier NOT NULL PRIMARY KEY,
          ProposedDescriptionAr nvarchar(200) NULL, ProposedDescriptionEn nvarchar(200) NULL,
          ProposedBrandNameAr nvarchar(200) NULL, ProposedBrandNameEn nvarchar(200) NULL,
          ProposedUnitDescriptionAr nvarchar(200) NULL, ProposedUnitDescriptionEn nvarchar(200) NULL,
          CONSTRAINT CK_ProductRequestLines_ProposedDescription_Pair CHECK((ProposedDescriptionAr IS NULL AND ProposedDescriptionEn IS NULL) OR (ProposedDescriptionAr IS NOT NULL AND ProposedDescriptionEn IS NOT NULL)),
          CONSTRAINT CK_ProductRequestLines_ProposedBrandName_Pair CHECK((ProposedBrandNameAr IS NULL AND ProposedBrandNameEn IS NULL) OR (ProposedBrandNameAr IS NOT NULL AND ProposedBrandNameEn IS NOT NULL)),
          CONSTRAINT CK_ProductRequestLines_ProposedUnitDescription_Pair CHECK((ProposedUnitDescriptionAr IS NULL AND ProposedUnitDescriptionEn IS NULL) OR (ProposedUnitDescriptionAr IS NOT NULL AND ProposedUnitDescriptionEn IS NOT NULL)));
        """;
}
