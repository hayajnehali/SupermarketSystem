using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات F-44 لعقود الكميات الصفّية في مخطط Inventory.
/// تطبق نفس predicates المعتمدة على Branch authoritative rows وCentral projections.
/// هذه عقود DDL معزولة وليست دليلاً على نشر المخطط أو EF Core/Migrations.
/// </summary>
public sealed class InventoryRowLocalCheckContractTests
{
    [Theory]
    [InlineData("BranchInventoryRowChecks")]
    [InlineData("CentralInventoryProjectionRowChecks")]
    public async Task Inventory_Row_Local_Checks_Enforce_Approved_Quantity_Boundaries_And_Are_Trusted(string databasePrefix)
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync(databasePrefix);
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync(InventorySchemaSql);

        // القيم الحدية الصحيحة: أصغر كمية موجبة 0.001، والكلفة صفر مسموحة.
        await database.ExecuteAsync("""
            INSERT INTO inventory.InventoryBatches
                (InventoryBatchId, OriginalQuantity, UnitCost)
            VALUES ('44000000-0000-0000-0000-000000000001', 0.001, 0);

            INSERT INTO inventory.InventoryBalances
                (InventoryBalanceId, OnHandQuantity, ReservedQuantity, QuarantinedQuantity, OtherUnavailableQuantity)
            VALUES ('44000000-0000-0000-0000-000000000002', 10, 2, 3, 1);

            INSERT INTO inventory.InventoryMovementLines
                (InventoryMovementLineId, Quantity)
            VALUES ('44000000-0000-0000-0000-000000000003', 0.001);

            INSERT INTO inventory.StockReservations
                (StockReservationId, RequestedQuantity, Quantity, BaseUnitConversionFactorSnapshot)
            VALUES ('44000000-0000-0000-0000-000000000004', 2.5, 3.000, 1.2);
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryBatches
                (InventoryBatchId, OriginalQuantity, UnitCost)
            VALUES ('44000000-0000-0000-0000-000000000011', 0, 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryBatches
                (InventoryBatchId, OriginalQuantity, UnitCost)
            VALUES ('44000000-0000-0000-0000-000000000012', 1, -0.001);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryBalances
                (InventoryBalanceId, OnHandQuantity, ReservedQuantity, QuarantinedQuantity, OtherUnavailableQuantity)
            VALUES ('44000000-0000-0000-0000-000000000013', -0.001, 0, 0, 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryBalances
                (InventoryBalanceId, OnHandQuantity, ReservedQuantity, QuarantinedQuantity, OtherUnavailableQuantity)
            VALUES ('44000000-0000-0000-0000-000000000014', 5, 3, 2, 0.001);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryMovementLines (InventoryMovementLineId, Quantity)
            VALUES ('44000000-0000-0000-0000-000000000015', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StockReservations
                (StockReservationId, RequestedQuantity, Quantity, BaseUnitConversionFactorSnapshot)
            VALUES ('44000000-0000-0000-0000-000000000016', 0, 0.000, 1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StockReservations
                (StockReservationId, RequestedQuantity, Quantity, BaseUnitConversionFactorSnapshot)
            VALUES ('44000000-0000-0000-0000-000000000017', 1, 1, 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StockReservations
                (StockReservationId, RequestedQuantity, Quantity, BaseUnitConversionFactorSnapshot)
            VALUES ('44000000-0000-0000-0000-000000000018', 2, 2.001, 1);
            """);

        var constraints = await database.QueryAsync("""
            SELECT name, is_disabled, is_not_trusted
            FROM sys.check_constraints
            WHERE parent_object_id IN
            (
                OBJECT_ID(N'inventory.InventoryBatches'),
                OBJECT_ID(N'inventory.InventoryBalances'),
                OBJECT_ID(N'inventory.InventoryMovementLines'),
                OBJECT_ID(N'inventory.StockReservations')
            )
            ORDER BY name;
            """);

        var expectedNames = new[]
        {
            "CK_InventoryBatches_OriginalQuantity_Positive",
            "CK_InventoryBatches_UnitCost_NonNegative",
            "CK_InventoryBalances_QuantityBuckets_NonNegative",
            "CK_InventoryBalances_UnavailableBuckets_WithinOnHand",
            "CK_InventoryMovementLines_Quantity_Positive",
            "CK_StockReservations_BaseQuantity_Conversion_Consistent",
            "CK_StockReservations_BaseUnitConversionFactorSnapshot_Positive",
            "CK_StockReservations_Quantity_Positive",
            "CK_StockReservations_RequestedQuantity_Positive"
        };

        Assert.Equal(expectedNames.OrderBy(name => name), constraints.Select(row => Assert.IsType<string>(row["name"])).OrderBy(name => name).ToArray());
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

    private const string InventorySchemaSql = """
        CREATE TABLE inventory.InventoryBatches
        (
            InventoryBatchId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryCheck_InventoryBatches PRIMARY KEY,
            OriginalQuantity decimal(18,3) NOT NULL,
            UnitCost decimal(18,3) NOT NULL,
            CONSTRAINT CK_InventoryBatches_OriginalQuantity_Positive CHECK (OriginalQuantity > 0),
            CONSTRAINT CK_InventoryBatches_UnitCost_NonNegative CHECK (UnitCost >= 0)
        );

        CREATE TABLE inventory.InventoryBalances
        (
            InventoryBalanceId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryCheck_InventoryBalances PRIMARY KEY,
            OnHandQuantity decimal(18,3) NOT NULL,
            ReservedQuantity decimal(18,3) NOT NULL,
            QuarantinedQuantity decimal(18,3) NOT NULL,
            OtherUnavailableQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_InventoryBalances_QuantityBuckets_NonNegative CHECK
                (OnHandQuantity >= 0 AND ReservedQuantity >= 0 AND QuarantinedQuantity >= 0 AND OtherUnavailableQuantity >= 0),
            CONSTRAINT CK_InventoryBalances_UnavailableBuckets_WithinOnHand CHECK
                (ReservedQuantity + QuarantinedQuantity + OtherUnavailableQuantity <= OnHandQuantity)
        );

        CREATE TABLE inventory.InventoryMovementLines
        (
            InventoryMovementLineId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryCheck_InventoryMovementLines PRIMARY KEY,
            Quantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_InventoryMovementLines_Quantity_Positive CHECK (Quantity > 0)
        );

        CREATE TABLE inventory.StockReservations
        (
            StockReservationId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryCheck_StockReservations PRIMARY KEY,
            RequestedQuantity decimal(18,3) NOT NULL,
            Quantity decimal(18,3) NOT NULL,
            BaseUnitConversionFactorSnapshot decimal(18,6) NOT NULL,
            CONSTRAINT CK_StockReservations_RequestedQuantity_Positive CHECK (RequestedQuantity > 0),
            CONSTRAINT CK_StockReservations_Quantity_Positive CHECK (Quantity > 0),
            CONSTRAINT CK_StockReservations_BaseUnitConversionFactorSnapshot_Positive CHECK (BaseUnitConversionFactorSnapshot > 0),
            CONSTRAINT CK_StockReservations_BaseQuantity_Conversion_Consistent
                CHECK (Quantity = ROUND(RequestedQuantity * BaseUnitConversionFactorSnapshot, 3))
        );
        """;
}
