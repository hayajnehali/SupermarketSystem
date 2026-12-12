using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات F-45 لقيود Pricing/Promotions المسماة وقوائم الأكواد في Central وإسقاطات Branch.
/// تتحقق من حدود القيم ومن أن القيود مفعّلة وموثوقة في SQL Server 2025.
/// </summary>
public sealed class PricingPromotionConstraintContractTests
{
    [Theory]
    [InlineData("CentralPricingPromotionChecks")]
    [InlineData("BranchPricingPromotionChecks")]
    public async Task Pricing_Promotion_Checks_Enforce_All_Approved_Row_Local_And_Code_Predicates(string databasePrefix)
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync(databasePrefix);
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA pricing;");
        await database.ExecuteAsync(SchemaSql);

        await database.ExecuteAsync(ValidRowsSql);

        foreach (var sql in InvalidRowsSql)
            await AssertCheckViolationAsync(database, sql);

        var constraints = await database.QueryAsync("""
            SELECT cc.name, cc.is_disabled, cc.is_not_trusted
            FROM sys.check_constraints AS cc
            WHERE SCHEMA_NAME(OBJECTPROPERTY(cc.object_id, 'SchemaId')) = N'pricing'
            ORDER BY cc.name;
            """);

        Assert.Equal(ExpectedConstraintNames.OrderBy(x => x),
            constraints.Select(x => Assert.IsType<string>(x["name"])).OrderBy(x => x).ToArray());
        Assert.All(constraints, row =>
        {
            Assert.Equal(false, row["is_disabled"]);
            Assert.Equal(false, row["is_not_trusted"]);
        });
    }

    private static async Task AssertCheckViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private static readonly string[] ExpectedConstraintNames =
    [
        "CK_CouponRedemptions_RedemptionStatus_Code",
        "CK_CouponRedemptions_TransactionType_Code",
        "CK_CouponUsageQuotas_QuotaStatus_Code",
        "CK_CouponUsageQuotas_UseBounds",
        "CK_CouponUsageQuotas_ValidityPeriod_Valid",
        "CK_Coupons_CouponStatus_Code",
        "CK_Coupons_MinimumOrderAmount_NonNegative",
        "CK_Coupons_UsageLimits_Positive_WhenPresent",
        "CK_Coupons_ValidityPeriod_Valid",
        "CK_PriceVersions_EffectivePeriod_Valid",
        "CK_PriceVersions_VersionNumber_Positive",
        "CK_PriceVersions_VersionStatus_Code",
        "CK_ProductPrices_EffectivePeriod_Valid",
        "CK_ProductPrices_UnitPrice_NonNegative",
        "CK_PromotionConditions_ConditionGroup_NonNegative",
        "CK_PromotionConditions_ConditionType_Code",
        "CK_PromotionConditions_LogicalOperator_Code",
        "CK_PromotionConditions_NumericThresholds_NonNegative",
        "CK_PromotionConditions_Operator_Code",
        "CK_PromotionRedemptions_AppliedQuantity_Positive_WhenPresent",
        "CK_PromotionRedemptions_DiscountAmount_NonNegative",
        "CK_PromotionRedemptions_TransactionType_Code",
        "CK_PromotionRewards_NumericValues_NonNegative",
        "CK_PromotionRewards_RewardType_Code",
        "CK_PromotionUsageQuotas_QuantityBounds",
        "CK_PromotionUsageQuotas_QuotaStatus_Code",
        "CK_PromotionUsageQuotas_UseBounds",
        "CK_PromotionUsageQuotas_ValidityPeriod_Valid",
        "CK_PromotionVersions_EffectivePeriod_Valid",
        "CK_PromotionVersions_VersionNumber_Positive",
        "CK_PromotionVersions_VersionStatus_Code",
        "CK_Promotions_BenefitLimits_NonNegative",
        "CK_Promotions_CombinationMode_Code",
        "CK_Promotions_EffectivePeriod_Valid",
        "CK_Promotions_PromotionScope_Code",
        "CK_Promotions_PromotionStatus_Code",
        "CK_Promotions_Version_Positive"
    ];

    private const string SchemaSql = """
        CREATE TABLE pricing.PriceVersions
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            VersionNumber int NOT NULL,
            VersionStatus tinyint NOT NULL,
            EffectiveFromUtc datetime2(3) NOT NULL,
            EffectiveToUtc datetime2(3) NULL,
            CONSTRAINT CK_PriceVersions_VersionNumber_Positive CHECK (VersionNumber > 0),
            CONSTRAINT CK_PriceVersions_EffectivePeriod_Valid CHECK (EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc),
            CONSTRAINT CK_PriceVersions_VersionStatus_Code CHECK (VersionStatus IN (1,2,3,4))
        );
        CREATE TABLE pricing.ProductPrices
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            UnitPrice decimal(18,3) NOT NULL,
            EffectiveFromUtc datetime2(3) NOT NULL,
            EffectiveToUtc datetime2(3) NULL,
            CONSTRAINT CK_ProductPrices_UnitPrice_NonNegative CHECK (UnitPrice >= 0),
            CONSTRAINT CK_ProductPrices_EffectivePeriod_Valid CHECK (EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc)
        );
        CREATE TABLE pricing.PromotionVersions
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            VersionNumber int NOT NULL,
            VersionStatus tinyint NOT NULL,
            EffectiveFromUtc datetime2(3) NOT NULL,
            EffectiveToUtc datetime2(3) NULL,
            CONSTRAINT CK_PromotionVersions_VersionNumber_Positive CHECK (VersionNumber > 0),
            CONSTRAINT CK_PromotionVersions_EffectivePeriod_Valid CHECK (EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc),
            CONSTRAINT CK_PromotionVersions_VersionStatus_Code CHECK (VersionStatus IN (1,2,3,4))
        );
        CREATE TABLE pricing.Promotions
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            Version int NOT NULL,
            PromotionScope tinyint NOT NULL,
            PromotionStatus tinyint NOT NULL,
            CombinationMode tinyint NOT NULL,
            EffectiveFromUtc datetime2(3) NOT NULL,
            EffectiveToUtc datetime2(3) NOT NULL,
            MaxBenefitQuantityPerOrder decimal(18,3) NULL,
            MaxBenefitQuantityPerCustomer decimal(18,3) NULL,
            MaxUsesPerCustomer int NULL,
            CONSTRAINT CK_Promotions_Version_Positive CHECK (Version > 0),
            CONSTRAINT CK_Promotions_EffectivePeriod_Valid CHECK (EffectiveToUtc > EffectiveFromUtc),
            CONSTRAINT CK_Promotions_BenefitLimits_NonNegative CHECK ((MaxBenefitQuantityPerOrder IS NULL OR MaxBenefitQuantityPerOrder >= 0) AND (MaxBenefitQuantityPerCustomer IS NULL OR MaxBenefitQuantityPerCustomer >= 0) AND (MaxUsesPerCustomer IS NULL OR MaxUsesPerCustomer >= 0)),
            CONSTRAINT CK_Promotions_PromotionScope_Code CHECK (PromotionScope IN (1,2)),
            CONSTRAINT CK_Promotions_PromotionStatus_Code CHECK (PromotionStatus IN (1,2,3,4,5,6)),
            CONSTRAINT CK_Promotions_CombinationMode_Code CHECK (CombinationMode IN (1,2))
        );
        CREATE TABLE pricing.PromotionConditions
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            ConditionGroup int NOT NULL,
            MinimumQuantity decimal(18,3) NULL,
            MinimumOrderAmount decimal(18,3) NULL,
            LogicalOperator tinyint NOT NULL,
            ConditionType tinyint NOT NULL,
            Operator tinyint NOT NULL,
            CONSTRAINT CK_PromotionConditions_ConditionGroup_NonNegative CHECK (ConditionGroup >= 0),
            CONSTRAINT CK_PromotionConditions_NumericThresholds_NonNegative CHECK ((MinimumQuantity IS NULL OR MinimumQuantity >= 0) AND (MinimumOrderAmount IS NULL OR MinimumOrderAmount >= 0)),
            CONSTRAINT CK_PromotionConditions_LogicalOperator_Code CHECK (LogicalOperator IN (1,2)),
            CONSTRAINT CK_PromotionConditions_ConditionType_Code CHECK (ConditionType IN (1,2,3,4)),
            CONSTRAINT CK_PromotionConditions_Operator_Code CHECK (Operator IN (1,2,3,4,5,6,7))
        );
        CREATE TABLE pricing.PromotionRewards
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            RewardType tinyint NOT NULL,
            DiscountPercent decimal(9,4) NULL,
            DiscountAmount decimal(18,3) NULL,
            FixedUnitPrice decimal(18,3) NULL,
            RewardQuantity decimal(18,3) NULL,
            MaximumDiscountAmount decimal(18,3) NULL,
            CONSTRAINT CK_PromotionRewards_NumericValues_NonNegative CHECK ((DiscountPercent IS NULL OR DiscountPercent >= 0) AND (DiscountAmount IS NULL OR DiscountAmount >= 0) AND (FixedUnitPrice IS NULL OR FixedUnitPrice >= 0) AND (RewardQuantity IS NULL OR RewardQuantity >= 0) AND (MaximumDiscountAmount IS NULL OR MaximumDiscountAmount >= 0)),
            CONSTRAINT CK_PromotionRewards_RewardType_Code CHECK (RewardType IN (1,2,3,4))
        );
        CREATE TABLE pricing.PromotionRedemptions
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            TransactionType tinyint NOT NULL,
            DiscountAmount decimal(18,3) NOT NULL,
            AppliedQuantity decimal(18,3) NULL,
            CONSTRAINT CK_PromotionRedemptions_DiscountAmount_NonNegative CHECK (DiscountAmount >= 0),
            CONSTRAINT CK_PromotionRedemptions_AppliedQuantity_Positive_WhenPresent CHECK (AppliedQuantity IS NULL OR AppliedQuantity > 0),
            CONSTRAINT CK_PromotionRedemptions_TransactionType_Code CHECK (TransactionType IN (1,2))
        );
        CREATE TABLE pricing.Coupons
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            CouponStatus tinyint NOT NULL,
            ValidFromUtc datetime2(3) NOT NULL,
            ValidToUtc datetime2(3) NOT NULL,
            MinimumOrderAmount decimal(18,3) NULL,
            MaximumTotalUses int NULL,
            MaximumUsesPerCustomer int NULL,
            CONSTRAINT CK_Coupons_ValidityPeriod_Valid CHECK (ValidToUtc > ValidFromUtc),
            CONSTRAINT CK_Coupons_MinimumOrderAmount_NonNegative CHECK (MinimumOrderAmount IS NULL OR MinimumOrderAmount >= 0),
            CONSTRAINT CK_Coupons_UsageLimits_Positive_WhenPresent CHECK ((MaximumTotalUses IS NULL OR MaximumTotalUses > 0) AND (MaximumUsesPerCustomer IS NULL OR MaximumUsesPerCustomer > 0)),
            CONSTRAINT CK_Coupons_CouponStatus_Code CHECK (CouponStatus IN (1,2,3,4))
        );
        CREATE TABLE pricing.CouponRedemptions
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            TransactionType tinyint NOT NULL,
            RedemptionStatus tinyint NOT NULL,
            CONSTRAINT CK_CouponRedemptions_TransactionType_Code CHECK (TransactionType IN (1,2)),
            CONSTRAINT CK_CouponRedemptions_RedemptionStatus_Code CHECK (RedemptionStatus IN (1,2,3))
        );
        CREATE TABLE pricing.PromotionUsageQuotas
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            AllocatedUses int NOT NULL,
            ConsumedUses int NOT NULL,
            AllocatedQuantity decimal(18,3) NOT NULL,
            ConsumedQuantity decimal(18,3) NOT NULL,
            ValidFromUtc datetime2(3) NOT NULL,
            ValidToUtc datetime2(3) NOT NULL,
            QuotaStatus tinyint NOT NULL,
            CONSTRAINT CK_PromotionUsageQuotas_UseBounds CHECK (AllocatedUses >= 0 AND ConsumedUses BETWEEN 0 AND AllocatedUses),
            CONSTRAINT CK_PromotionUsageQuotas_QuantityBounds CHECK (AllocatedQuantity >= 0 AND ConsumedQuantity BETWEEN 0 AND AllocatedQuantity),
            CONSTRAINT CK_PromotionUsageQuotas_ValidityPeriod_Valid CHECK (ValidToUtc > ValidFromUtc),
            CONSTRAINT CK_PromotionUsageQuotas_QuotaStatus_Code CHECK (QuotaStatus IN (1,2,3,4,5))
        );
        CREATE TABLE pricing.CouponUsageQuotas
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            AllocatedUses int NOT NULL,
            ConsumedUses int NOT NULL,
            ValidFromUtc datetime2(3) NOT NULL,
            ValidToUtc datetime2(3) NOT NULL,
            QuotaStatus tinyint NOT NULL,
            CONSTRAINT CK_CouponUsageQuotas_UseBounds CHECK (AllocatedUses >= 0 AND ConsumedUses BETWEEN 0 AND AllocatedUses),
            CONSTRAINT CK_CouponUsageQuotas_ValidityPeriod_Valid CHECK (ValidToUtc > ValidFromUtc),
            CONSTRAINT CK_CouponUsageQuotas_QuotaStatus_Code CHECK (QuotaStatus IN (1,2,3,4,5))
        );
        """;

    private const string ValidRowsSql = """
        INSERT INTO pricing.PriceVersions VALUES ('45000000-0000-0000-0000-000000000001',1,1,'2026-01-01',NULL);
        INSERT INTO pricing.ProductPrices VALUES ('45000000-0000-0000-0000-000000000002',0,'2026-01-01',NULL);
        INSERT INTO pricing.PromotionVersions VALUES ('45000000-0000-0000-0000-000000000003',1,1,'2026-01-01',NULL);
        INSERT INTO pricing.Promotions VALUES ('45000000-0000-0000-0000-000000000004',1,1,1,1,'2026-01-01','2027-01-01',NULL,NULL,NULL);
        INSERT INTO pricing.PromotionConditions VALUES ('45000000-0000-0000-0000-000000000005',0,NULL,NULL,1,1,1);
        INSERT INTO pricing.PromotionRewards VALUES ('45000000-0000-0000-0000-000000000006',1,NULL,NULL,NULL,NULL,NULL);
        INSERT INTO pricing.PromotionRedemptions VALUES ('45000000-0000-0000-0000-000000000007',1,0,NULL);
        INSERT INTO pricing.Coupons VALUES ('45000000-0000-0000-0000-000000000008',1,'2026-01-01','2027-01-01',NULL,NULL,NULL);
        INSERT INTO pricing.CouponRedemptions VALUES ('45000000-0000-0000-0000-000000000009',1,1);
        INSERT INTO pricing.PromotionUsageQuotas VALUES ('45000000-0000-0000-0000-000000000010',0,0,0,0,'2026-01-01','2027-01-01',1);
        INSERT INTO pricing.CouponUsageQuotas VALUES ('45000000-0000-0000-0000-000000000011',0,0,'2026-01-01','2027-01-01',1);
        """;

    private static readonly string[] InvalidRowsSql =
    [
        "INSERT INTO pricing.PriceVersions VALUES ('45000000-0000-0000-0000-000000000101',0,1,'2026-01-01',NULL)",
        "INSERT INTO pricing.PriceVersions VALUES ('45000000-0000-0000-0000-000000000102',1,1,'2026-01-02','2026-01-01')",
        "INSERT INTO pricing.PriceVersions VALUES ('45000000-0000-0000-0000-000000000103',1,9,'2026-01-01',NULL)",
        "INSERT INTO pricing.ProductPrices VALUES ('45000000-0000-0000-0000-000000000104',-0.001,'2026-01-01',NULL)",
        "INSERT INTO pricing.ProductPrices VALUES ('45000000-0000-0000-0000-000000000105',1,'2026-01-02','2026-01-01')",
        "INSERT INTO pricing.PromotionVersions VALUES ('45000000-0000-0000-0000-000000000106',0,1,'2026-01-01',NULL)",
        "INSERT INTO pricing.PromotionVersions VALUES ('45000000-0000-0000-0000-000000000107',1,1,'2026-01-02','2026-01-01')",
        "INSERT INTO pricing.PromotionVersions VALUES ('45000000-0000-0000-0000-000000000108',1,0,'2026-01-01',NULL)",
        "INSERT INTO pricing.Promotions VALUES ('45000000-0000-0000-0000-000000000109',0,1,1,1,'2026-01-01','2027-01-01',NULL,NULL,NULL)",
        "INSERT INTO pricing.Promotions VALUES ('45000000-0000-0000-0000-000000000110',1,1,1,1,'2027-01-01','2026-01-01',NULL,NULL,NULL)",
        "INSERT INTO pricing.Promotions VALUES ('45000000-0000-0000-0000-000000000111',1,1,1,1,'2026-01-01','2027-01-01',-1,NULL,NULL)",
        "INSERT INTO pricing.Promotions VALUES ('45000000-0000-0000-0000-000000000112',1,3,1,1,'2026-01-01','2027-01-01',NULL,NULL,NULL)",
        "INSERT INTO pricing.Promotions VALUES ('45000000-0000-0000-0000-000000000113',1,1,7,1,'2026-01-01','2027-01-01',NULL,NULL,NULL)",
        "INSERT INTO pricing.Promotions VALUES ('45000000-0000-0000-0000-000000000114',1,1,1,3,'2026-01-01','2027-01-01',NULL,NULL,NULL)",
        "INSERT INTO pricing.PromotionConditions VALUES ('45000000-0000-0000-0000-000000000115',-1,NULL,NULL,1,1,1)",
        "INSERT INTO pricing.PromotionConditions VALUES ('45000000-0000-0000-0000-000000000116',0,-1,NULL,1,1,1)",
        "INSERT INTO pricing.PromotionConditions VALUES ('45000000-0000-0000-0000-000000000117',0,NULL,NULL,3,1,1)",
        "INSERT INTO pricing.PromotionConditions VALUES ('45000000-0000-0000-0000-000000000118',0,NULL,NULL,1,5,1)",
        "INSERT INTO pricing.PromotionConditions VALUES ('45000000-0000-0000-0000-000000000119',0,NULL,NULL,1,1,8)",
        "INSERT INTO pricing.PromotionRewards VALUES ('45000000-0000-0000-0000-000000000120',5,NULL,NULL,NULL,NULL,NULL)",
        "INSERT INTO pricing.PromotionRewards VALUES ('45000000-0000-0000-0000-000000000121',1,-1,NULL,NULL,NULL,NULL)",
        "INSERT INTO pricing.PromotionRedemptions VALUES ('45000000-0000-0000-0000-000000000122',3,0,NULL)",
        "INSERT INTO pricing.PromotionRedemptions VALUES ('45000000-0000-0000-0000-000000000123',1,-1,NULL)",
        "INSERT INTO pricing.PromotionRedemptions VALUES ('45000000-0000-0000-0000-000000000124',1,0,0)",
        "INSERT INTO pricing.Coupons VALUES ('45000000-0000-0000-0000-000000000125',1,'2027-01-01','2026-01-01',NULL,NULL,NULL)",
        "INSERT INTO pricing.Coupons VALUES ('45000000-0000-0000-0000-000000000126',1,'2026-01-01','2027-01-01',-1,NULL,NULL)",
        "INSERT INTO pricing.Coupons VALUES ('45000000-0000-0000-0000-000000000127',1,'2026-01-01','2027-01-01',NULL,0,NULL)",
        "INSERT INTO pricing.Coupons VALUES ('45000000-0000-0000-0000-000000000128',0,'2026-01-01','2027-01-01',NULL,NULL,NULL)",
        "INSERT INTO pricing.CouponRedemptions VALUES ('45000000-0000-0000-0000-000000000129',3,1)",
        "INSERT INTO pricing.CouponRedemptions VALUES ('45000000-0000-0000-0000-000000000130',1,4)",
        "INSERT INTO pricing.PromotionUsageQuotas VALUES ('45000000-0000-0000-0000-000000000131',1,2,0,0,'2026-01-01','2027-01-01',1)",
        "INSERT INTO pricing.PromotionUsageQuotas VALUES ('45000000-0000-0000-0000-000000000132',0,0,1,2,'2026-01-01','2027-01-01',1)",
        "INSERT INTO pricing.PromotionUsageQuotas VALUES ('45000000-0000-0000-0000-000000000133',0,0,0,0,'2027-01-01','2026-01-01',1)",
        "INSERT INTO pricing.PromotionUsageQuotas VALUES ('45000000-0000-0000-0000-000000000134',0,0,0,0,'2026-01-01','2027-01-01',6)",
        "INSERT INTO pricing.CouponUsageQuotas VALUES ('45000000-0000-0000-0000-000000000135',1,2,'2026-01-01','2027-01-01',1)",
        "INSERT INTO pricing.CouponUsageQuotas VALUES ('45000000-0000-0000-0000-000000000136',0,0,'2027-01-01','2026-01-01',1)",
        "INSERT INTO pricing.CouponUsageQuotas VALUES ('45000000-0000-0000-0000-000000000137',0,0,'2026-01-01','2027-01-01',6)"
    ];
}
