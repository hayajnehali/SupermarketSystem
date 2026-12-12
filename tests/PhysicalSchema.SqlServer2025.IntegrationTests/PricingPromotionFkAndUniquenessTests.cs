using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات F-45 لعلاقات Pricing/Promotions المحلية ومفاتيح redemption وquota.
/// تميّز Central authority عن Branch projections ولا تنشئ أي FK عابر لقواعد البيانات.
/// </summary>
public sealed class PricingPromotionFkAndUniquenessTests
{
    [Fact]
    public async Task Central_Pricing_Fks_Actor_References_Customer_Sources_And_Idempotency_Keys_Are_Enforced()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralPricingPromotionFks");
        Assert.StartsWith("17.", database.ProductVersion);
        await CreateSchemasAsync(database);
        await database.ExecuteAsync(BaseSchemaSql);
        await database.ExecuteAsync(CentralFkSql);
        await database.ExecuteAsync(IndexSql);
        await database.ExecuteAsync(SeedSql);

        var fks = await database.QueryAsync("""
            SELECT fk.name, fk.delete_referential_action_desc, fk.is_disabled, fk.is_not_trusted,
                   OBJECT_SCHEMA_NAME(fk.parent_object_id) AS DependentSchema
            FROM sys.foreign_keys fk
            WHERE fk.name LIKE N'FK_Pricing_%'
            ORDER BY fk.name;
            """);
        Assert.Equal(CentralForeignKeyNames.OrderBy(x => x),
            fks.Select(x => Assert.IsType<string>(x["name"])).OrderBy(x => x).ToArray());
        Assert.All(fks, row =>
        {
            Assert.Equal("NO_ACTION", row["delete_referential_action_desc"]?.ToString());
            Assert.Equal(false, row["is_disabled"]);
            Assert.Equal(false, row["is_not_trusted"]);
        });

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO pricing.PriceVersions
                (PriceVersionId, CreatedByUserId, ApprovedByUserId)
            VALUES ('45000000-0000-0000-0000-000000000901',
                    '45000000-0000-0000-0000-000000000099', NULL);
            """);
        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO pricing.PromotionRedemptions
                (PromotionRedemptionId, PromotionId, TransactionType, TransactionId, CustomerId)
            VALUES ('45000000-0000-0000-0000-000000000902',
                    '45000000-0000-0000-0000-000000000201', 1,
                    '45000000-0000-0000-0000-000000000999',
                    '45000000-0000-0000-0000-000000000099');
            """);
        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM auth.Users WHERE UserId = '45000000-0000-0000-0000-000000000001';
            """);

        await AssertUniqueViolationAsync(database, """
            INSERT INTO pricing.PromotionRedemptions
                (PromotionRedemptionId, PromotionId, TransactionType, TransactionId, TransactionLineId, CustomerId)
            VALUES ('45000000-0000-0000-0000-000000000903',
                    '45000000-0000-0000-0000-000000000201', 1,
                    '45000000-0000-0000-0000-000000000701', NULL, NULL);
            """);
        await AssertUniqueViolationAsync(database, """
            INSERT INTO pricing.CouponRedemptions
                (CouponRedemptionId, CouponId, PromotionRedemptionId, TransactionType, TransactionId, CustomerId)
            VALUES ('45000000-0000-0000-0000-000000000904',
                    '45000000-0000-0000-0000-000000000301',
                    '45000000-0000-0000-0000-000000000401', 1,
                    '45000000-0000-0000-0000-000000000701', NULL);
            """);
        await AssertUniqueViolationAsync(database, """
            INSERT INTO pricing.PromotionUsageQuotas
                (PromotionUsageQuotaId, PromotionId, BranchId, CustomerId, ValidFromUtc, IssuedByUserId)
            VALUES ('45000000-0000-0000-0000-000000000905',
                    '45000000-0000-0000-0000-000000000201',
                    '45000000-0000-0000-0000-000000000101', NULL,
                    '2026-12-01', '45000000-0000-0000-0000-000000000001');
            """);

        var indexes = await database.QueryAsync("""
            SELECT name, is_unique, has_filter
            FROM sys.indexes
            WHERE object_id IN
            (
                OBJECT_ID(N'pricing.PromotionRedemptions'),
                OBJECT_ID(N'pricing.CouponRedemptions'),
                OBJECT_ID(N'pricing.PromotionUsageQuotas'),
                OBJECT_ID(N'pricing.CouponUsageQuotas')
            )
              AND name LIKE N'UX_%'
            ORDER BY name;
            """);
        Assert.Equal(ExpectedUniqueIndexNames.OrderBy(x => x),
            indexes.Select(x => Assert.IsType<string>(x["name"])).OrderBy(x => x).ToArray());
        Assert.All(indexes, row => Assert.Equal(true, row["is_unique"]));
    }

    [Fact]
    public async Task Branch_Pricing_Projection_Uses_Only_Local_Catalog_And_Pricing_Fks()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPricingPromotionFks");
        Assert.StartsWith("17.", database.ProductVersion);
        await CreateSchemasAsync(database);
        await database.ExecuteAsync(BaseSchemaSql);
        await database.ExecuteAsync(BranchFkSql);
        await database.ExecuteAsync(IndexSql);
        await database.ExecuteAsync(SeedSql);

        var fks = await database.QueryAsync("""
            SELECT fk.name, fk.delete_referential_action_desc, fk.is_disabled, fk.is_not_trusted
            FROM sys.foreign_keys fk
            WHERE fk.name LIKE N'FK_Pricing_%'
            ORDER BY fk.name;
            """);
        Assert.Equal(BranchForeignKeyNames.OrderBy(x => x),
            fks.Select(x => Assert.IsType<string>(x["name"])).OrderBy(x => x).ToArray());
        Assert.All(fks, row =>
        {
            Assert.Equal("NO_ACTION", row["delete_referential_action_desc"]?.ToString());
            Assert.Equal(false, row["is_disabled"]);
            Assert.Equal(false, row["is_not_trusted"]);
        });

        // Central-owned CustomerId, BranchId and actor GUIDs remain correlations in Branch, not local identity FKs.
        var forbiddenLocalFks = await database.QueryAsync("""
            SELECT fk.name
            FROM sys.foreign_keys fk
            WHERE fk.name LIKE N'FK_Pricing_%'
              AND
              (
                OBJECT_NAME(fk.referenced_object_id) IN (N'Users', N'Customers', N'Branches')
              );
            """);
        Assert.Empty(forbiddenLocalFks);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO pricing.ProductPrices
                (ProductPriceId, PriceVersionId, ProductId, ProductUnitId, CreatedByUserId, ApprovedByUserId)
            VALUES ('45000000-0000-0000-0000-000000000911',
                    '45000000-0000-0000-0000-000000000999',
                    '45000000-0000-0000-0000-000000000501',
                    '45000000-0000-0000-0000-000000000601',
                    '45000000-0000-0000-0000-000000000001',
                    '45000000-0000-0000-0000-000000000001');
            """);
        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM catalog.Products WHERE ProductId = '45000000-0000-0000-0000-000000000501';
            """);
    }

    private static async Task CreateSchemasAsync(SqlServer2025TestDatabase database)
    {
        await database.ExecuteAsync("CREATE SCHEMA auth;");
        await database.ExecuteAsync("CREATE SCHEMA crm;");
        await database.ExecuteAsync("CREATE SCHEMA org;");
        await database.ExecuteAsync("CREATE SCHEMA catalog;");
        await database.ExecuteAsync("CREATE SCHEMA pricing;");
    }

    private static async Task AssertForeignKeyViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private static async Task AssertUniqueViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.True(exception.Number is 2601 or 2627, $"Expected unique violation, got {exception.Number}.");
    }

    private static readonly string[] CentralForeignKeyNames =
    [
        "FK_Pricing_ProductPrices_PriceVersions",
        "FK_Pricing_ProductPrices_Products",
        "FK_Pricing_ProductPrices_ProductUnits",
        "FK_Pricing_Promotions_PromotionVersions",
        "FK_Pricing_PromotionConditions_Promotions",
        "FK_Pricing_PromotionConditions_Products",
        "FK_Pricing_PromotionConditions_ProductCategories",
        "FK_Pricing_PromotionRewards_Promotions",
        "FK_Pricing_PromotionRewards_Products",
        "FK_Pricing_PromotionRewards_ProductUnits",
        "FK_Pricing_Coupons_Promotions",
        "FK_Pricing_PromotionRedemptions_Promotions",
        "FK_Pricing_PromotionRedemptions_Customers",
        "FK_Pricing_CouponRedemptions_Coupons",
        "FK_Pricing_CouponRedemptions_Customers",
        "FK_Pricing_CouponRedemptions_PromotionRedemptions",
        "FK_Pricing_PromotionUsageQuotas_Promotions",
        "FK_Pricing_PromotionUsageQuotas_Branches",
        "FK_Pricing_PromotionUsageQuotas_Customers",
        "FK_Pricing_PromotionUsageQuotas_IssuedBy",
        "FK_Pricing_CouponUsageQuotas_Coupons",
        "FK_Pricing_CouponUsageQuotas_Branches",
        "FK_Pricing_CouponUsageQuotas_Customers",
        "FK_Pricing_CouponUsageQuotas_IssuedBy",
        "FK_Pricing_PriceVersions_CreatedBy",
        "FK_Pricing_PriceVersions_ApprovedBy",
        "FK_Pricing_ProductPrices_CreatedBy",
        "FK_Pricing_ProductPrices_ApprovedBy",
        "FK_Pricing_PromotionVersions_CreatedBy",
        "FK_Pricing_PromotionVersions_ApprovedBy",
        "FK_Pricing_Promotions_CreatedBy",
        "FK_Pricing_Promotions_ApprovedBy",
        "FK_Pricing_Coupons_CreatedBy",
        "FK_Pricing_Coupons_ApprovedBy"
    ];

    private static readonly string[] BranchForeignKeyNames =
    [
        "FK_Pricing_ProductPrices_PriceVersions",
        "FK_Pricing_ProductPrices_Products",
        "FK_Pricing_ProductPrices_ProductUnits",
        "FK_Pricing_Promotions_PromotionVersions",
        "FK_Pricing_PromotionConditions_Promotions",
        "FK_Pricing_PromotionConditions_Products",
        "FK_Pricing_PromotionConditions_ProductCategories",
        "FK_Pricing_PromotionRewards_Promotions",
        "FK_Pricing_PromotionRewards_Products",
        "FK_Pricing_PromotionRewards_ProductUnits",
        "FK_Pricing_Coupons_Promotions",
        "FK_Pricing_PromotionRedemptions_Promotions",
        "FK_Pricing_CouponRedemptions_Coupons",
        "FK_Pricing_CouponRedemptions_PromotionRedemptions",
        "FK_Pricing_PromotionUsageQuotas_Promotions",
        "FK_Pricing_CouponUsageQuotas_Coupons"
    ];

    private static readonly string[] ExpectedUniqueIndexNames =
    [
        "UX_PromotionRedemptions_Promotion_Transaction",
        "UX_CouponRedemptions_Coupon_Transaction",
        "UX_PromotionUsageQuotas_BranchWide",
        "UX_PromotionUsageQuotas_Customer",
        "UX_CouponUsageQuotas_BranchWide",
        "UX_CouponUsageQuotas_Customer"
    ];

    private const string BaseSchemaSql = """
        CREATE TABLE auth.Users (UserId uniqueidentifier NOT NULL PRIMARY KEY, AccountType tinyint NOT NULL);
        CREATE TABLE crm.Customers (CustomerId uniqueidentifier NOT NULL PRIMARY KEY);
        CREATE TABLE org.Branches (BranchId uniqueidentifier NOT NULL PRIMARY KEY);
        CREATE TABLE catalog.Products (ProductId uniqueidentifier NOT NULL PRIMARY KEY);
        CREATE TABLE catalog.ProductCategories (ProductCategoryId uniqueidentifier NOT NULL PRIMARY KEY);
        CREATE TABLE catalog.ProductUnits
        (
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT PK_Pricing_ProductUnits PRIMARY KEY (ProductId, ProductUnitId)
        );
        CREATE TABLE pricing.PriceVersions
        (
            PriceVersionId uniqueidentifier NOT NULL PRIMARY KEY,
            CreatedByUserId uniqueidentifier NOT NULL,
            ApprovedByUserId uniqueidentifier NULL
        );
        CREATE TABLE pricing.ProductPrices
        (
            ProductPriceId uniqueidentifier NOT NULL PRIMARY KEY,
            PriceVersionId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CreatedByUserId uniqueidentifier NOT NULL,
            ApprovedByUserId uniqueidentifier NOT NULL
        );
        CREATE TABLE pricing.PromotionVersions
        (
            PromotionVersionId uniqueidentifier NOT NULL PRIMARY KEY,
            CreatedByUserId uniqueidentifier NOT NULL,
            ApprovedByUserId uniqueidentifier NULL
        );
        CREATE TABLE pricing.Promotions
        (
            PromotionId uniqueidentifier NOT NULL PRIMARY KEY,
            PromotionVersionId uniqueidentifier NOT NULL,
            CreatedByUserId uniqueidentifier NOT NULL,
            ApprovedByUserId uniqueidentifier NULL
        );
        CREATE TABLE pricing.PromotionConditions
        (
            PromotionConditionId uniqueidentifier NOT NULL PRIMARY KEY,
            PromotionId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NULL,
            ProductCategoryId uniqueidentifier NULL
        );
        CREATE TABLE pricing.PromotionRewards
        (
            PromotionRewardId uniqueidentifier NOT NULL PRIMARY KEY,
            PromotionId uniqueidentifier NOT NULL,
            TargetProductId uniqueidentifier NULL,
            TargetProductUnitId uniqueidentifier NULL
        );
        CREATE TABLE pricing.Coupons
        (
            CouponId uniqueidentifier NOT NULL PRIMARY KEY,
            PromotionId uniqueidentifier NOT NULL,
            CreatedByUserId uniqueidentifier NOT NULL,
            ApprovedByUserId uniqueidentifier NULL
        );
        CREATE TABLE pricing.PromotionRedemptions
        (
            PromotionRedemptionId uniqueidentifier NOT NULL PRIMARY KEY,
            PromotionId uniqueidentifier NOT NULL,
            TransactionType tinyint NOT NULL,
            TransactionId uniqueidentifier NOT NULL,
            TransactionLineId uniqueidentifier NULL,
            CustomerId uniqueidentifier NULL
        );
        CREATE TABLE pricing.CouponRedemptions
        (
            CouponRedemptionId uniqueidentifier NOT NULL PRIMARY KEY,
            CouponId uniqueidentifier NOT NULL,
            PromotionRedemptionId uniqueidentifier NULL,
            TransactionType tinyint NOT NULL,
            TransactionId uniqueidentifier NOT NULL,
            CustomerId uniqueidentifier NULL
        );
        CREATE TABLE pricing.PromotionUsageQuotas
        (
            PromotionUsageQuotaId uniqueidentifier NOT NULL PRIMARY KEY,
            PromotionId uniqueidentifier NOT NULL,
            BranchId uniqueidentifier NOT NULL,
            CustomerId uniqueidentifier NULL,
            IssuedByUserId uniqueidentifier NOT NULL,
            ValidFromUtc datetime2(3) NOT NULL
        );
        CREATE TABLE pricing.CouponUsageQuotas
        (
            CouponUsageQuotaId uniqueidentifier NOT NULL PRIMARY KEY,
            CouponId uniqueidentifier NOT NULL,
            BranchId uniqueidentifier NOT NULL,
            CustomerId uniqueidentifier NULL,
            IssuedByUserId uniqueidentifier NOT NULL,
            ValidFromUtc datetime2(3) NOT NULL
        );
        """;

    private const string CentralFkSql = """
        ALTER TABLE pricing.ProductPrices ADD
            CONSTRAINT FK_Pricing_ProductPrices_PriceVersions FOREIGN KEY (PriceVersionId) REFERENCES pricing.PriceVersions(PriceVersionId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_ProductPrices_Products FOREIGN KEY (ProductId) REFERENCES catalog.Products(ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_ProductPrices_ProductUnits FOREIGN KEY (ProductId, ProductUnitId) REFERENCES catalog.ProductUnits(ProductId, ProductUnitId) ON DELETE NO ACTION;
        ALTER TABLE pricing.Promotions ADD CONSTRAINT FK_Pricing_Promotions_PromotionVersions FOREIGN KEY (PromotionVersionId) REFERENCES pricing.PromotionVersions(PromotionVersionId) ON DELETE NO ACTION;
        ALTER TABLE pricing.PromotionConditions ADD
            CONSTRAINT FK_Pricing_PromotionConditions_Promotions FOREIGN KEY (PromotionId) REFERENCES pricing.Promotions(PromotionId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionConditions_Products FOREIGN KEY (ProductId) REFERENCES catalog.Products(ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionConditions_ProductCategories FOREIGN KEY (ProductCategoryId) REFERENCES catalog.ProductCategories(ProductCategoryId) ON DELETE NO ACTION;
        ALTER TABLE pricing.PromotionRewards ADD
            CONSTRAINT FK_Pricing_PromotionRewards_Promotions FOREIGN KEY (PromotionId) REFERENCES pricing.Promotions(PromotionId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionRewards_Products FOREIGN KEY (TargetProductId) REFERENCES catalog.Products(ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionRewards_ProductUnits FOREIGN KEY (TargetProductId, TargetProductUnitId) REFERENCES catalog.ProductUnits(ProductId, ProductUnitId) ON DELETE NO ACTION;
        ALTER TABLE pricing.Coupons ADD CONSTRAINT FK_Pricing_Coupons_Promotions FOREIGN KEY (PromotionId) REFERENCES pricing.Promotions(PromotionId) ON DELETE NO ACTION;
        ALTER TABLE pricing.PromotionRedemptions ADD
            CONSTRAINT FK_Pricing_PromotionRedemptions_Promotions FOREIGN KEY (PromotionId) REFERENCES pricing.Promotions(PromotionId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionRedemptions_Customers FOREIGN KEY (CustomerId) REFERENCES crm.Customers(CustomerId) ON DELETE NO ACTION;
        ALTER TABLE pricing.CouponRedemptions ADD
            CONSTRAINT FK_Pricing_CouponRedemptions_Coupons FOREIGN KEY (CouponId) REFERENCES pricing.Coupons(CouponId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_CouponRedemptions_Customers FOREIGN KEY (CustomerId) REFERENCES crm.Customers(CustomerId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_CouponRedemptions_PromotionRedemptions FOREIGN KEY (PromotionRedemptionId) REFERENCES pricing.PromotionRedemptions(PromotionRedemptionId) ON DELETE NO ACTION;
        ALTER TABLE pricing.PromotionUsageQuotas ADD
            CONSTRAINT FK_Pricing_PromotionUsageQuotas_Promotions FOREIGN KEY (PromotionId) REFERENCES pricing.Promotions(PromotionId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionUsageQuotas_Branches FOREIGN KEY (BranchId) REFERENCES org.Branches(BranchId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionUsageQuotas_Customers FOREIGN KEY (CustomerId) REFERENCES crm.Customers(CustomerId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionUsageQuotas_IssuedBy FOREIGN KEY (IssuedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION;
        ALTER TABLE pricing.CouponUsageQuotas ADD
            CONSTRAINT FK_Pricing_CouponUsageQuotas_Coupons FOREIGN KEY (CouponId) REFERENCES pricing.Coupons(CouponId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_CouponUsageQuotas_Branches FOREIGN KEY (BranchId) REFERENCES org.Branches(BranchId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_CouponUsageQuotas_Customers FOREIGN KEY (CustomerId) REFERENCES crm.Customers(CustomerId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_CouponUsageQuotas_IssuedBy FOREIGN KEY (IssuedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION;
        ALTER TABLE pricing.PriceVersions ADD
            CONSTRAINT FK_Pricing_PriceVersions_CreatedBy FOREIGN KEY (CreatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PriceVersions_ApprovedBy FOREIGN KEY (ApprovedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION;
        ALTER TABLE pricing.ProductPrices ADD
            CONSTRAINT FK_Pricing_ProductPrices_CreatedBy FOREIGN KEY (CreatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_ProductPrices_ApprovedBy FOREIGN KEY (ApprovedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION;
        ALTER TABLE pricing.PromotionVersions ADD
            CONSTRAINT FK_Pricing_PromotionVersions_CreatedBy FOREIGN KEY (CreatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionVersions_ApprovedBy FOREIGN KEY (ApprovedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION;
        ALTER TABLE pricing.Promotions ADD
            CONSTRAINT FK_Pricing_Promotions_CreatedBy FOREIGN KEY (CreatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_Promotions_ApprovedBy FOREIGN KEY (ApprovedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION;
        ALTER TABLE pricing.Coupons ADD
            CONSTRAINT FK_Pricing_Coupons_CreatedBy FOREIGN KEY (CreatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_Coupons_ApprovedBy FOREIGN KEY (ApprovedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION;
        """;

    private const string BranchFkSql = """
        ALTER TABLE pricing.ProductPrices ADD
            CONSTRAINT FK_Pricing_ProductPrices_PriceVersions FOREIGN KEY (PriceVersionId) REFERENCES pricing.PriceVersions(PriceVersionId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_ProductPrices_Products FOREIGN KEY (ProductId) REFERENCES catalog.Products(ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_ProductPrices_ProductUnits FOREIGN KEY (ProductId, ProductUnitId) REFERENCES catalog.ProductUnits(ProductId, ProductUnitId) ON DELETE NO ACTION;
        ALTER TABLE pricing.Promotions ADD CONSTRAINT FK_Pricing_Promotions_PromotionVersions FOREIGN KEY (PromotionVersionId) REFERENCES pricing.PromotionVersions(PromotionVersionId) ON DELETE NO ACTION;
        ALTER TABLE pricing.PromotionConditions ADD
            CONSTRAINT FK_Pricing_PromotionConditions_Promotions FOREIGN KEY (PromotionId) REFERENCES pricing.Promotions(PromotionId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionConditions_Products FOREIGN KEY (ProductId) REFERENCES catalog.Products(ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionConditions_ProductCategories FOREIGN KEY (ProductCategoryId) REFERENCES catalog.ProductCategories(ProductCategoryId) ON DELETE NO ACTION;
        ALTER TABLE pricing.PromotionRewards ADD
            CONSTRAINT FK_Pricing_PromotionRewards_Promotions FOREIGN KEY (PromotionId) REFERENCES pricing.Promotions(PromotionId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionRewards_Products FOREIGN KEY (TargetProductId) REFERENCES catalog.Products(ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_PromotionRewards_ProductUnits FOREIGN KEY (TargetProductId, TargetProductUnitId) REFERENCES catalog.ProductUnits(ProductId, ProductUnitId) ON DELETE NO ACTION;
        ALTER TABLE pricing.Coupons ADD CONSTRAINT FK_Pricing_Coupons_Promotions FOREIGN KEY (PromotionId) REFERENCES pricing.Promotions(PromotionId) ON DELETE NO ACTION;
        ALTER TABLE pricing.PromotionRedemptions ADD
            CONSTRAINT FK_Pricing_PromotionRedemptions_Promotions FOREIGN KEY (PromotionId) REFERENCES pricing.Promotions(PromotionId) ON DELETE NO ACTION;
        ALTER TABLE pricing.CouponRedemptions ADD
            CONSTRAINT FK_Pricing_CouponRedemptions_Coupons FOREIGN KEY (CouponId) REFERENCES pricing.Coupons(CouponId) ON DELETE NO ACTION,
            CONSTRAINT FK_Pricing_CouponRedemptions_PromotionRedemptions FOREIGN KEY (PromotionRedemptionId) REFERENCES pricing.PromotionRedemptions(PromotionRedemptionId) ON DELETE NO ACTION;
        ALTER TABLE pricing.PromotionUsageQuotas ADD CONSTRAINT FK_Pricing_PromotionUsageQuotas_Promotions FOREIGN KEY (PromotionId) REFERENCES pricing.Promotions(PromotionId) ON DELETE NO ACTION;
        ALTER TABLE pricing.CouponUsageQuotas ADD CONSTRAINT FK_Pricing_CouponUsageQuotas_Coupons FOREIGN KEY (CouponId) REFERENCES pricing.Coupons(CouponId) ON DELETE NO ACTION;
        """;

    private const string IndexSql = """
        CREATE UNIQUE INDEX UX_PromotionRedemptions_Promotion_Transaction
            ON pricing.PromotionRedemptions(PromotionId, TransactionType, TransactionId, TransactionLineId);
        CREATE UNIQUE INDEX UX_CouponRedemptions_Coupon_Transaction
            ON pricing.CouponRedemptions(CouponId, TransactionType, TransactionId);
        CREATE UNIQUE INDEX UX_PromotionUsageQuotas_BranchWide
            ON pricing.PromotionUsageQuotas(PromotionId, BranchId, ValidFromUtc) WHERE CustomerId IS NULL;
        CREATE UNIQUE INDEX UX_PromotionUsageQuotas_Customer
            ON pricing.PromotionUsageQuotas(PromotionId, BranchId, CustomerId, ValidFromUtc) WHERE CustomerId IS NOT NULL;
        CREATE UNIQUE INDEX UX_CouponUsageQuotas_BranchWide
            ON pricing.CouponUsageQuotas(CouponId, BranchId, ValidFromUtc) WHERE CustomerId IS NULL;
        CREATE UNIQUE INDEX UX_CouponUsageQuotas_Customer
            ON pricing.CouponUsageQuotas(CouponId, BranchId, CustomerId, ValidFromUtc) WHERE CustomerId IS NOT NULL;
        """;

    private const string SeedSql = """
        INSERT INTO auth.Users VALUES
            ('45000000-0000-0000-0000-000000000001',1),
            ('45000000-0000-0000-0000-000000000002',1);
        INSERT INTO crm.Customers VALUES ('45000000-0000-0000-0000-000000000601');
        INSERT INTO org.Branches VALUES ('45000000-0000-0000-0000-000000000101');
        INSERT INTO catalog.Products VALUES ('45000000-0000-0000-0000-000000000501');
        INSERT INTO catalog.ProductCategories VALUES ('45000000-0000-0000-0000-000000000551');
        INSERT INTO catalog.ProductUnits VALUES
            ('45000000-0000-0000-0000-000000000501','45000000-0000-0000-0000-000000000601');
        INSERT INTO pricing.PriceVersions VALUES
            ('45000000-0000-0000-0000-000000000151','45000000-0000-0000-0000-000000000001',NULL);
        INSERT INTO pricing.ProductPrices VALUES
            ('45000000-0000-0000-0000-000000000152','45000000-0000-0000-0000-000000000151',
             '45000000-0000-0000-0000-000000000501','45000000-0000-0000-0000-000000000601',
             '45000000-0000-0000-0000-000000000001','45000000-0000-0000-0000-000000000002');
        INSERT INTO pricing.PromotionVersions VALUES
            ('45000000-0000-0000-0000-000000000181','45000000-0000-0000-0000-000000000001',NULL);
        INSERT INTO pricing.Promotions VALUES
            ('45000000-0000-0000-0000-000000000201','45000000-0000-0000-0000-000000000181',
             '45000000-0000-0000-0000-000000000001',NULL);
        INSERT INTO pricing.PromotionConditions VALUES
            ('45000000-0000-0000-0000-000000000211','45000000-0000-0000-0000-000000000201',
             '45000000-0000-0000-0000-000000000501','45000000-0000-0000-0000-000000000551');
        INSERT INTO pricing.PromotionRewards VALUES
            ('45000000-0000-0000-0000-000000000221','45000000-0000-0000-0000-000000000201',
             '45000000-0000-0000-0000-000000000501','45000000-0000-0000-0000-000000000601');
        INSERT INTO pricing.Coupons VALUES
            ('45000000-0000-0000-0000-000000000301','45000000-0000-0000-0000-000000000201',
             '45000000-0000-0000-0000-000000000001',NULL);
        INSERT INTO pricing.PromotionRedemptions VALUES
            ('45000000-0000-0000-0000-000000000401','45000000-0000-0000-0000-000000000201',1,
             '45000000-0000-0000-0000-000000000701',NULL,'45000000-0000-0000-0000-000000000601');
        INSERT INTO pricing.CouponRedemptions VALUES
            ('45000000-0000-0000-0000-000000000402','45000000-0000-0000-0000-000000000301',
             '45000000-0000-0000-0000-000000000401',1,
             '45000000-0000-0000-0000-000000000701','45000000-0000-0000-0000-000000000601');
        INSERT INTO pricing.PromotionUsageQuotas VALUES
            ('45000000-0000-0000-0000-000000000411','45000000-0000-0000-0000-000000000201',
             '45000000-0000-0000-0000-000000000101',NULL,'45000000-0000-0000-0000-000000000001','2026-12-01');
        INSERT INTO pricing.CouponUsageQuotas VALUES
            ('45000000-0000-0000-0000-000000000412','45000000-0000-0000-0000-000000000301',
             '45000000-0000-0000-0000-000000000101',NULL,'45000000-0000-0000-0000-000000000001','2026-12-01');
        """;
}
