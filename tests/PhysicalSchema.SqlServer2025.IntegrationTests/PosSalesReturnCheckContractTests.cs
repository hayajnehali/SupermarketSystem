using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات F-46-03 لقيود فواتير البيع ولقطات السمات وتوزيع الخصومات وفحص/تصريف المرتجعات.
/// تثبت 12 predicate معتمدة على نسخ Branch وCentral المتزامنة، مع تفعيل القيود وثقتها.
/// </summary>
public sealed class PosSalesReturnCheckContractTests
{
    [Theory]
    [InlineData("BranchPosSalesChecks")]
    [InlineData("CentralPosSalesHistoryChecks")]
    public async Task Pos_Sales_And_Return_Checks_Reject_Invalid_Rows_And_Remain_Trusted(string databasePrefix)
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync(databasePrefix);
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync(SchemaSql);
        await database.ExecuteAsync(ValidRowsSql);

        foreach (var sql in InvalidRowsSql)
        {
            var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
            Assert.Equal(547, exception.Number);
        }

        var constraints = await database.QueryAsync("""
            SELECT cc.name, cc.is_disabled, cc.is_not_trusted
            FROM sys.check_constraints AS cc
            WHERE OBJECT_SCHEMA_NAME(cc.parent_object_id) = N'sales'
            ORDER BY cc.name;
            """);

        Assert.Equal(ExpectedNames.OrderBy(x => x),
            constraints.Select(x => Assert.IsType<string>(x["name"])).OrderBy(x => x).ToArray());
        Assert.All(constraints, row =>
        {
            Assert.Equal(false, row["is_disabled"]);
            Assert.Equal(false, row["is_not_trusted"]);
        });
    }

    private static readonly string[] ExpectedNames =
    [
        "CK_SalesInvoiceDiscountLineAllocations_AllocatedAmount_NonNegative",
        "CK_SalesInvoiceDiscountLineAllocations_AllocationBasisAmount_Positive",
        "CK_SalesInvoiceLineAttributeSnapshots_DisplayOrder_NonNegative",
        "CK_SalesInvoiceLineAttributeSnapshots_ValueGroup_MatchesType",
        "CK_SalesInvoiceLines_BaseQuantity_Positive",
        "CK_SalesInvoiceLines_ConversionFactorSnapshot_Positive",
        "CK_SalesInvoiceLines_DiscountAmount_NotAboveGross",
        "CK_SalesInvoiceLines_MonetaryAmounts_NonNegative",
        "CK_SalesInvoiceLines_NetAmount_MatchesGrossLessDiscount",
        "CK_SalesInvoiceLines_Quantity_Positive",
        "CK_SalesReturnDispositions_Quantity_Positive",
        "CK_SalesReturnInspections_InspectedQuantity_Positive"
    ];

    private const string SchemaSql = """
        CREATE TABLE sales.SalesInvoiceLines
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            Quantity decimal(18,3) NOT NULL,
            BaseQuantity decimal(18,3) NOT NULL,
            ConversionFactorSnapshot decimal(18,6) NOT NULL,
            UnitPrice decimal(18,3) NOT NULL,
            GrossLineAmount decimal(18,3) NOT NULL,
            DiscountAmount decimal(18,3) NOT NULL,
            NetLineAmount decimal(18,3) NOT NULL,
            CONSTRAINT CK_SalesInvoiceLines_Quantity_Positive CHECK (Quantity > 0),
            CONSTRAINT CK_SalesInvoiceLines_BaseQuantity_Positive CHECK (BaseQuantity > 0),
            CONSTRAINT CK_SalesInvoiceLines_ConversionFactorSnapshot_Positive CHECK (ConversionFactorSnapshot > 0),
            CONSTRAINT CK_SalesInvoiceLines_MonetaryAmounts_NonNegative CHECK (UnitPrice >= 0 AND GrossLineAmount >= 0 AND DiscountAmount >= 0 AND NetLineAmount >= 0),
            CONSTRAINT CK_SalesInvoiceLines_DiscountAmount_NotAboveGross CHECK (DiscountAmount <= GrossLineAmount),
            CONSTRAINT CK_SalesInvoiceLines_NetAmount_MatchesGrossLessDiscount CHECK (NetLineAmount = GrossLineAmount - DiscountAmount)
        );

        CREATE TABLE sales.SalesInvoiceLineAttributeSnapshots
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            DisplayOrder int NOT NULL,
            ValueType tinyint NOT NULL,
            TextValueAr nvarchar(200) NULL,
            TextValueEn nvarchar(200) NULL,
            NumberValue decimal(18,4) NULL,
            BooleanValue bit NULL,
            DateValue date NULL,
            CONSTRAINT CK_SalesInvoiceLineAttributeSnapshots_DisplayOrder_NonNegative CHECK (DisplayOrder >= 0),
            CONSTRAINT CK_SalesInvoiceLineAttributeSnapshots_ValueGroup_MatchesType CHECK
            (
                (ValueType = 1 AND TextValueAr IS NOT NULL AND TextValueEn IS NOT NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NULL)
                OR (ValueType = 2 AND TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NOT NULL AND BooleanValue IS NULL AND DateValue IS NULL)
                OR (ValueType = 3 AND TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NOT NULL AND DateValue IS NULL)
                OR (ValueType = 4 AND TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NOT NULL)
            )
        );

        CREATE TABLE sales.SalesInvoiceDiscountLineAllocations
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            AllocationBasisAmount decimal(18,3) NOT NULL,
            AllocatedAmount decimal(18,3) NOT NULL,
            CONSTRAINT CK_SalesInvoiceDiscountLineAllocations_AllocationBasisAmount_Positive CHECK (AllocationBasisAmount > 0),
            CONSTRAINT CK_SalesInvoiceDiscountLineAllocations_AllocatedAmount_NonNegative CHECK (AllocatedAmount >= 0)
        );

        CREATE TABLE sales.SalesReturnInspections
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            InspectedQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_SalesReturnInspections_InspectedQuantity_Positive CHECK (InspectedQuantity > 0)
        );

        CREATE TABLE sales.SalesReturnDispositions
        (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            Quantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_SalesReturnDispositions_Quantity_Positive CHECK (Quantity > 0)
        );
        """;

    private const string ValidRowsSql = """
        INSERT INTO sales.SalesInvoiceLines VALUES
            ('46000000-0000-0000-0000-000000000001', 1, 1, 1, 10, 10, 0, 10);
        INSERT INTO sales.SalesInvoiceLineAttributeSnapshots VALUES
            ('46000000-0000-0000-0000-000000000002', 0, 1, N'قطعة', N'Piece', NULL, NULL, NULL),
            ('46000000-0000-0000-0000-000000000003', 1, 2, NULL, NULL, 0, NULL, NULL),
            ('46000000-0000-0000-0000-000000000004', 2, 3, NULL, NULL, NULL, 0, NULL),
            ('46000000-0000-0000-0000-000000000005', 3, 4, NULL, NULL, NULL, NULL, '2026-12-12');
        INSERT INTO sales.SalesInvoiceDiscountLineAllocations VALUES
            ('46000000-0000-0000-0000-000000000006', 0.001, 0),
            ('46000000-0000-0000-0000-000000000007', 10, 10);
        INSERT INTO sales.SalesReturnInspections VALUES ('46000000-0000-0000-0000-000000000008', 0.001);
        INSERT INTO sales.SalesReturnDispositions VALUES ('46000000-0000-0000-0000-000000000009', 0.001);
        """;

    private static readonly string[] InvalidRowsSql =
    [
        "INSERT INTO sales.SalesInvoiceLines VALUES ('46000000-0000-0000-0000-000000000101', 0, 1, 1, 10, 10, 0, 10)",
        "INSERT INTO sales.SalesInvoiceLines VALUES ('46000000-0000-0000-0000-000000000102', 1, 0, 1, 10, 10, 0, 10)",
        "INSERT INTO sales.SalesInvoiceLines VALUES ('46000000-0000-0000-0000-000000000103', 1, 1, 0, 10, 10, 0, 10)",
        "INSERT INTO sales.SalesInvoiceLines VALUES ('46000000-0000-0000-0000-000000000104', 1, 1, 1, -1, 10, 0, 10)",
        "INSERT INTO sales.SalesInvoiceLines VALUES ('46000000-0000-0000-0000-000000000105', 1, 1, 1, 10, 10, 11, -1)",
        "INSERT INTO sales.SalesInvoiceLines VALUES ('46000000-0000-0000-0000-000000000106', 1, 1, 1, 10, 10, 2, 9)",
        "INSERT INTO sales.SalesInvoiceLineAttributeSnapshots VALUES ('46000000-0000-0000-0000-000000000107', -1, 1, N'قطعة', N'Piece', NULL, NULL, NULL)",
        "INSERT INTO sales.SalesInvoiceLineAttributeSnapshots VALUES ('46000000-0000-0000-0000-000000000108', 0, 1, N'قطعة', NULL, NULL, NULL, NULL)",
        "INSERT INTO sales.SalesInvoiceLineAttributeSnapshots VALUES ('46000000-0000-0000-0000-000000000109', 0, 1, N'قطعة', N'Piece', 3, NULL, NULL)",
        "INSERT INTO sales.SalesInvoiceLineAttributeSnapshots VALUES ('46000000-0000-0000-0000-000000000110', 0, 9, NULL, NULL, NULL, NULL, NULL)",
        "INSERT INTO sales.SalesInvoiceDiscountLineAllocations VALUES ('46000000-0000-0000-0000-000000000111', 0, 0)",
        "INSERT INTO sales.SalesInvoiceDiscountLineAllocations VALUES ('46000000-0000-0000-0000-000000000112', 1, -0.001)",
        "INSERT INTO sales.SalesReturnInspections VALUES ('46000000-0000-0000-0000-000000000113', 0)",
        "INSERT INTO sales.SalesReturnDispositions VALUES ('46000000-0000-0000-0000-000000000114', 0)"
    ];
}
