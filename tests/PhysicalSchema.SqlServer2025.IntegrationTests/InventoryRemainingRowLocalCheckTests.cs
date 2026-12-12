using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات استكمال قيود الكميات المتبقية في F-44 على SQL Server 2025.
/// Completes the F-44 row-local CHECK evidence beyond the shared batch/balance/movement/reservation checks.
/// Covers Branch-only allocation checks and the remaining Branch/Central inventory projection checks,
/// including Central stocktake batch snapshots. These are isolated SQL Server 2025 DDL contracts,
/// not production schema deployment or EF Core/Migrations evidence.
/// </summary>
public sealed class InventoryRemainingRowLocalCheckTests
{
    [Fact]
    public async Task Branch_Inventory_Remaining_Row_Local_Checks_Reject_Invalid_Quantities_And_Are_Trusted()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchInventoryRemainingChecks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync(BranchSchemaSql);

        await database.ExecuteAsync("""
            INSERT INTO inventory.StockReservationAllocations VALUES
                ('66000000-0000-0000-0000-000000000001', 0.001);
            INSERT INTO inventory.InventoryQuarantines VALUES
                ('66000000-0000-0000-0000-000000000002', 0.001);
            INSERT INTO inventory.InventoryDisposalRequestLines VALUES
                ('66000000-0000-0000-0000-000000000003', 0.001);
            INSERT INTO inventory.InventoryDisposalLines VALUES
                ('66000000-0000-0000-0000-000000000004', 0.001);
            INSERT INTO inventory.StockIncreaseRequests VALUES
                ('66000000-0000-0000-0000-000000000005', 0.001);
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StockReservationAllocations VALUES
                ('66000000-0000-0000-0000-000000000011', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryQuarantines VALUES
                ('66000000-0000-0000-0000-000000000012', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryDisposalRequestLines VALUES
                ('66000000-0000-0000-0000-000000000013', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryDisposalLines VALUES
                ('66000000-0000-0000-0000-000000000014', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StockIncreaseRequests VALUES
                ('66000000-0000-0000-0000-000000000015', 0);
            """);

        var expectedNames = new[]
        {
            "CK_StockReservationAllocations_AllocatedQuantity_Positive",
            "CK_InventoryQuarantines_Quantity_Positive",
            "CK_InventoryDisposalRequestLines_RequestedQuantity_Positive",
            "CK_InventoryDisposalLines_DisposedQuantity_Positive",
            "CK_StockIncreaseRequests_RequestedQuantity_Positive"
        };
        await AssertExactTrustedChecksAsync(database, expectedNames);
    }

    [Fact]
    public async Task Central_Inventory_Projection_And_Stocktake_Snapshot_Checks_Reject_Invalid_Quantities_And_Are_Trusted()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralInventoryRemainingChecks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync(CentralSchemaSql);

        await database.ExecuteAsync("""
            INSERT INTO inventory.InventoryQuarantines VALUES
                ('66100000-0000-0000-0000-000000000001', 0.001);
            INSERT INTO inventory.InventoryDisposalRequestLines VALUES
                ('66100000-0000-0000-0000-000000000002', 0.001);
            INSERT INTO inventory.InventoryDisposalLines VALUES
                ('66100000-0000-0000-0000-000000000003', 0.001);
            INSERT INTO inventory.StockIncreaseRequests VALUES
                ('66100000-0000-0000-0000-000000000004', 0.001);
            INSERT INTO inventory.StocktakeScopeLineBatchSnapshots
                (SnapshotId, OnHandQuantitySnapshot, ReservedQuantitySnapshot, QuarantinedQuantitySnapshot,
                 OtherUnavailableQuantitySnapshot, UnitCostSnapshot)
            VALUES
                ('66100000-0000-0000-0000-000000000005', 0, 0, 0, 0, 0);
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryQuarantines VALUES
                ('66100000-0000-0000-0000-000000000011', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryDisposalRequestLines VALUES
                ('66100000-0000-0000-0000-000000000012', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.InventoryDisposalLines VALUES
                ('66100000-0000-0000-0000-000000000013', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StockIncreaseRequests VALUES
                ('66100000-0000-0000-0000-000000000014', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StocktakeScopeLineBatchSnapshots
                (SnapshotId, OnHandQuantitySnapshot, ReservedQuantitySnapshot, QuarantinedQuantitySnapshot,
                 OtherUnavailableQuantitySnapshot, UnitCostSnapshot)
            VALUES
                ('66100000-0000-0000-0000-000000000015', -0.001, 0, 0, 0, 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StocktakeScopeLineBatchSnapshots
                (SnapshotId, OnHandQuantitySnapshot, ReservedQuantitySnapshot, QuarantinedQuantitySnapshot,
                 OtherUnavailableQuantitySnapshot, UnitCostSnapshot)
            VALUES
                ('66100000-0000-0000-0000-000000000016', 0, -0.001, 0, 0, 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StocktakeScopeLineBatchSnapshots
                (SnapshotId, OnHandQuantitySnapshot, ReservedQuantitySnapshot, QuarantinedQuantitySnapshot,
                 OtherUnavailableQuantitySnapshot, UnitCostSnapshot)
            VALUES
                ('66100000-0000-0000-0000-000000000017', 0, 0, -0.001, 0, 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StocktakeScopeLineBatchSnapshots
                (SnapshotId, OnHandQuantitySnapshot, ReservedQuantitySnapshot, QuarantinedQuantitySnapshot,
                 OtherUnavailableQuantitySnapshot, UnitCostSnapshot)
            VALUES
                ('66100000-0000-0000-0000-000000000018', 0, 0, 0, -0.001, 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO inventory.StocktakeScopeLineBatchSnapshots
                (SnapshotId, OnHandQuantitySnapshot, ReservedQuantitySnapshot, QuarantinedQuantitySnapshot,
                 OtherUnavailableQuantitySnapshot, UnitCostSnapshot)
            VALUES
                ('66100000-0000-0000-0000-000000000019', 0, 0, 0, 0, -0.001);
            """);

        var expectedNames = new[]
        {
            "CK_InventoryQuarantines_Quantity_Positive",
            "CK_InventoryDisposalRequestLines_RequestedQuantity_Positive",
            "CK_InventoryDisposalLines_DisposedQuantity_Positive",
            "CK_StockIncreaseRequests_RequestedQuantity_Positive",
            "CK_StocktakeScopeLineBatchSnapshots_QuantityBuckets_NonNegative",
            "CK_StocktakeScopeLineBatchSnapshots_UnitCostSnapshot_NonNegative"
        };
        await AssertExactTrustedChecksAsync(database, expectedNames);
    }

    private static async Task AssertExactTrustedChecksAsync(SqlServer2025TestDatabase database, string[] expectedNames)
    {
        var checks = await database.QueryAsync("""
            SELECT cc.name, cc.is_disabled, cc.is_not_trusted
            FROM sys.check_constraints AS cc
            WHERE cc.parent_object_id IN
            (
                SELECT t.object_id
                FROM sys.tables AS t
                WHERE SCHEMA_NAME(t.schema_id) = N'inventory'
            )
            ORDER BY cc.name;
            """);

        Assert.Equal(expectedNames.OrderBy(x => x),
            checks.Select(row => Assert.IsType<string>(row["name"])).OrderBy(x => x).ToArray());
        Assert.All(checks, row =>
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

    private const string BranchSchemaSql = """
        CREATE TABLE inventory.StockReservationAllocations
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_RemainingChecks_Allocations PRIMARY KEY,
            AllocatedQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_StockReservationAllocations_AllocatedQuantity_Positive CHECK (AllocatedQuantity > 0)
        );
        CREATE TABLE inventory.InventoryQuarantines
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_RemainingChecks_Quarantines PRIMARY KEY,
            Quantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_InventoryQuarantines_Quantity_Positive CHECK (Quantity > 0)
        );
        CREATE TABLE inventory.InventoryDisposalRequestLines
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_RemainingChecks_DisposalRequestLines PRIMARY KEY,
            RequestedQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_InventoryDisposalRequestLines_RequestedQuantity_Positive CHECK (RequestedQuantity > 0)
        );
        CREATE TABLE inventory.InventoryDisposalLines
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_RemainingChecks_DisposalLines PRIMARY KEY,
            DisposedQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_InventoryDisposalLines_DisposedQuantity_Positive CHECK (DisposedQuantity > 0)
        );
        CREATE TABLE inventory.StockIncreaseRequests
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_RemainingChecks_IncreaseRequests PRIMARY KEY,
            RequestedQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_StockIncreaseRequests_RequestedQuantity_Positive CHECK (RequestedQuantity > 0)
        );
        """;

    private const string CentralSchemaSql = """
        CREATE TABLE inventory.InventoryQuarantines
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_RemainingChecks_CentralQuarantines PRIMARY KEY,
            Quantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_InventoryQuarantines_Quantity_Positive CHECK (Quantity > 0)
        );
        CREATE TABLE inventory.InventoryDisposalRequestLines
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_RemainingChecks_CentralDisposalRequestLines PRIMARY KEY,
            RequestedQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_InventoryDisposalRequestLines_RequestedQuantity_Positive CHECK (RequestedQuantity > 0)
        );
        CREATE TABLE inventory.InventoryDisposalLines
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_RemainingChecks_CentralDisposalLines PRIMARY KEY,
            DisposedQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_InventoryDisposalLines_DisposedQuantity_Positive CHECK (DisposedQuantity > 0)
        );
        CREATE TABLE inventory.StockIncreaseRequests
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_RemainingChecks_CentralIncreaseRequests PRIMARY KEY,
            RequestedQuantity decimal(18,3) NOT NULL,
            CONSTRAINT CK_StockIncreaseRequests_RequestedQuantity_Positive CHECK (RequestedQuantity > 0)
        );
        CREATE TABLE inventory.StocktakeScopeLineBatchSnapshots
        (
            SnapshotId uniqueidentifier NOT NULL CONSTRAINT PK_RemainingChecks_Snapshots PRIMARY KEY,
            OnHandQuantitySnapshot decimal(18,3) NOT NULL,
            ReservedQuantitySnapshot decimal(18,3) NOT NULL,
            QuarantinedQuantitySnapshot decimal(18,3) NOT NULL,
            OtherUnavailableQuantitySnapshot decimal(18,3) NOT NULL,
            UnitCostSnapshot decimal(18,3) NOT NULL,
            CONSTRAINT CK_StocktakeScopeLineBatchSnapshots_QuantityBuckets_NonNegative CHECK
                (OnHandQuantitySnapshot >= 0 AND ReservedQuantitySnapshot >= 0
                 AND QuarantinedQuantitySnapshot >= 0 AND OtherUnavailableQuantitySnapshot >= 0),
            CONSTRAINT CK_StocktakeScopeLineBatchSnapshots_UnitCostSnapshot_NonNegative CHECK
                (UnitCostSnapshot >= 0)
        );
        """;
}
