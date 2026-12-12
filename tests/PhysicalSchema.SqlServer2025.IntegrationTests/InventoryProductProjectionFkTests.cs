using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات F-44-01 لعلاقات Branch Inventory مع إسقاطات Product وProductUnit المحلية.
/// تثبت رفض المنتجات والوحدات غير الموجودة أو التابعة لمنتج آخر، مع NO ACTION.
/// هذه عقود DDL معزولة وليست دليلاً على نشر المخطط أو EF Core/Migrations.
/// </summary>
public sealed class InventoryProductProjectionFkTests
{
    [Fact]
    public async Task Branch_Inventory_Product_And_ProductUnit_References_Must_Be_Local_And_Exact()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchInventoryProductFk");
        Assert.StartsWith("17.", database.ProductVersion);

        // SQL Server requires CREATE SCHEMA to be the only statement in its batch; keep each schema in a separate call.
        await database.ExecuteAsync("CREATE SCHEMA catalog;");
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync(SchemaSql);

        await database.ExecuteAsync("""
            INSERT INTO catalog.Products (ProductId)
            VALUES
                ('44000000-0000-0000-0000-000000000001'),
                ('44000000-0000-0000-0000-000000000002');

            INSERT INTO catalog.ProductUnits (ProductId, ProductUnitId)
            VALUES
                ('44000000-0000-0000-0000-000000000001', '44100000-0000-0000-0000-000000000001'),
                ('44000000-0000-0000-0000-000000000002', '44100000-0000-0000-0000-000000000002');
            """);

        await database.ExecuteAsync("""
            INSERT INTO inventory.InventoryBatches (RowId, ProductId, ProductUnitId)
            VALUES ('44200000-0000-0000-0000-000000000001',
                    '44000000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000001');
            INSERT INTO inventory.InventoryBalances (RowId, ProductId, ProductUnitId)
            VALUES ('44200000-0000-0000-0000-000000000002',
                    '44000000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000001');
            INSERT INTO inventory.InventoryMovementLines (RowId, ProductId, ProductUnitId)
            VALUES ('44200000-0000-0000-0000-000000000003',
                    '44000000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000001');
            INSERT INTO inventory.StockReservations (RowId, ProductId, ProductUnitId, RequestedProductUnitId)
            VALUES ('44200000-0000-0000-0000-000000000004',
                    '44000000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000001');
            INSERT INTO inventory.StockReservationAllocations (RowId, ProductId, ProductUnitId)
            VALUES ('44200000-0000-0000-0000-000000000005',
                    '44000000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000001');
            INSERT INTO inventory.StockTransferReceiptLines (RowId, ProductId, ProductUnitId)
            VALUES ('44200000-0000-0000-0000-000000000006',
                    '44000000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000001');
            INSERT INTO inventory.StockIncreaseRequests (RowId, ProductId, ProductUnitId)
            VALUES ('44200000-0000-0000-0000-000000000007',
                    '44000000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000001');
            INSERT INTO inventory.StocktakeLocks (RowId, ProductId)
            VALUES ('44200000-0000-0000-0000-000000000008',
                    '44000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO inventory.InventoryBatches (RowId, ProductId, ProductUnitId)
            VALUES ('44200000-0000-0000-0000-000000000011',
                    '44000000-0000-0000-0000-000000000099',
                    '44100000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO inventory.InventoryBatches (RowId, ProductId, ProductUnitId)
            VALUES ('44200000-0000-0000-0000-000000000012',
                    '44000000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000002');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO inventory.StockReservations (RowId, ProductId, ProductUnitId, RequestedProductUnitId)
            VALUES ('44200000-0000-0000-0000-000000000013',
                    '44000000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000001',
                    '44100000-0000-0000-0000-000000000002');
            """);

        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM catalog.Products
            WHERE ProductId = '44000000-0000-0000-0000-000000000001';
            """);

        var foreignKeys = await database.QueryAsync("""
            SELECT fk.name AS ForeignKeyName,
                   fk.delete_referential_action_desc AS DeleteAction,
                   fk.is_disabled AS IsDisabled,
                   fk.is_not_trusted AS IsNotTrusted,
                   OBJECT_NAME(fk.parent_object_id) AS DependentTable,
                   OBJECT_NAME(fk.referenced_object_id) AS PrincipalTable
            FROM sys.foreign_keys AS fk
            WHERE OBJECT_SCHEMA_NAME(fk.parent_object_id) = N'inventory'
              AND OBJECT_SCHEMA_NAME(fk.referenced_object_id) = N'catalog';
            """);

        var expectedNames = new[]
        {
            "FK_InventoryBatches_Products_ProductId",
            "FK_InventoryBatches_ProductUnits_ProductId_ProductUnitId",
            "FK_InventoryBalances_Products_ProductId",
            "FK_InventoryBalances_ProductUnits_ProductId_ProductUnitId",
            "FK_InventoryMovementLines_Products_ProductId",
            "FK_InventoryMovementLines_ProductUnits_ProductId_ProductUnitId",
            "FK_StockReservations_Products_ProductId",
            "FK_StockReservations_ProductUnits_ProductId_ProductUnitId",
            "FK_StockReservations_ProductUnits_ProductId_RequestedProductUnitId",
            "FK_StockReservationAllocations_Products_ProductId",
            "FK_StockReservationAllocations_ProductUnits_ProductId_ProductUnitId",
            "FK_StockTransferReceiptLines_Products_ProductId",
            "FK_StockTransferReceiptLines_ProductUnits_ProductId_ProductUnitId",
            "FK_StockIncreaseRequests_Products_ProductId",
            "FK_StockIncreaseRequests_ProductUnits_ProductId_ProductUnitId",
            "FK_StocktakeLocks_Products_ProductId"
        };

        Assert.Equal(expectedNames.OrderBy(name => name),
            foreignKeys.Select(row => Assert.IsType<string>(row["ForeignKeyName"])).OrderBy(name => name).ToArray());
        Assert.All(foreignKeys, row =>
        {
            Assert.Equal("NO_ACTION", row["DeleteAction"]?.ToString());
            Assert.Equal(false, row["IsDisabled"]);
            Assert.Equal(false, row["IsNotTrusted"]);
        });

        Assert.Equal(8, foreignKeys.Count(row => row["PrincipalTable"]?.ToString() == "ProductUnits"));
        Assert.Equal(8, foreignKeys.Count(row => row["PrincipalTable"]?.ToString() == "Products"));
    }

    private static async Task AssertForeignKeyViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private const string SchemaSql = """
        CREATE TABLE catalog.Products
        (
            ProductId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryFk_Products PRIMARY KEY
        );

        CREATE TABLE catalog.ProductUnits
        (
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT PK_InventoryFk_ProductUnits PRIMARY KEY (ProductId, ProductUnitId),
            CONSTRAINT FK_InventoryFk_ProductUnits_Products FOREIGN KEY (ProductId)
                REFERENCES catalog.Products (ProductId) ON DELETE NO ACTION
        );

        CREATE TABLE inventory.InventoryBatches
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryFk_Batches PRIMARY KEY,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_InventoryBatches_Products_ProductId FOREIGN KEY (ProductId)
                REFERENCES catalog.Products (ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_InventoryBatches_ProductUnits_ProductId_ProductUnitId FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits (ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE inventory.InventoryBalances
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryFk_Balances PRIMARY KEY,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_InventoryBalances_Products_ProductId FOREIGN KEY (ProductId)
                REFERENCES catalog.Products (ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_InventoryBalances_ProductUnits_ProductId_ProductUnitId FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits (ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE inventory.InventoryMovementLines
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryFk_MovementLines PRIMARY KEY,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_InventoryMovementLines_Products_ProductId FOREIGN KEY (ProductId)
                REFERENCES catalog.Products (ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_InventoryMovementLines_ProductUnits_ProductId_ProductUnitId FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits (ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE inventory.StockReservations
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryFk_Reservations PRIMARY KEY,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            RequestedProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_StockReservations_Products_ProductId FOREIGN KEY (ProductId)
                REFERENCES catalog.Products (ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_StockReservations_ProductUnits_ProductId_ProductUnitId FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits (ProductId, ProductUnitId) ON DELETE NO ACTION,
            CONSTRAINT FK_StockReservations_ProductUnits_ProductId_RequestedProductUnitId FOREIGN KEY (ProductId, RequestedProductUnitId)
                REFERENCES catalog.ProductUnits (ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE inventory.StockReservationAllocations
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryFk_Allocations PRIMARY KEY,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_StockReservationAllocations_Products_ProductId FOREIGN KEY (ProductId)
                REFERENCES catalog.Products (ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_StockReservationAllocations_ProductUnits_ProductId_ProductUnitId FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits (ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE inventory.StockTransferReceiptLines
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryFk_ReceiptLines PRIMARY KEY,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_StockTransferReceiptLines_Products_ProductId FOREIGN KEY (ProductId)
                REFERENCES catalog.Products (ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_StockTransferReceiptLines_ProductUnits_ProductId_ProductUnitId FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits (ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE inventory.StockIncreaseRequests
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryFk_IncreaseRequests PRIMARY KEY,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_StockIncreaseRequests_Products_ProductId FOREIGN KEY (ProductId)
                REFERENCES catalog.Products (ProductId) ON DELETE NO ACTION,
            CONSTRAINT FK_StockIncreaseRequests_ProductUnits_ProductId_ProductUnitId FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits (ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE inventory.StocktakeLocks
        (
            RowId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryFk_StocktakeLocks PRIMARY KEY,
            ProductId uniqueidentifier NOT NULL,
            CONSTRAINT FK_StocktakeLocks_Products_ProductId FOREIGN KEY (ProductId)
                REFERENCES catalog.Products (ProductId) ON DELETE NO ACTION
        );
        """;
}
