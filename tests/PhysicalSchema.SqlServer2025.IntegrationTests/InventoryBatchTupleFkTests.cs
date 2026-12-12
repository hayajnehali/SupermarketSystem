using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات F-44-02 لإثبات تطابق الدفعة والمنتج ووحدة المخزون في علاقات Branch.
/// عقود DDL معزولة على SQL Server 2025 وليست نشرًا للمخطط أو EF Core/Migrations.
/// </summary>
public sealed class InventoryBatchTupleFkTests
{
    [Fact]
    public async Task Branch_Inventory_Dependents_Must_Reference_The_Exact_Batch_Product_Unit_Tuple()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchInventoryBatchTupleFk");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA catalog;");
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync(SchemaSql);

        await database.ExecuteAsync("""
            INSERT INTO catalog.Products VALUES
                ('55000000-0000-0000-0000-000000000001'),
                ('55000000-0000-0000-0000-000000000002');
            INSERT INTO catalog.ProductUnits VALUES
                ('55000000-0000-0000-0000-000000000001','55100000-0000-0000-0000-000000000001'),
                ('55000000-0000-0000-0000-000000000002','55100000-0000-0000-0000-000000000002');
            INSERT INTO inventory.InventoryBatches VALUES
                ('55200000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000001','55100000-0000-0000-0000-000000000001'),
                ('55200000-0000-0000-0000-000000000002','55000000-0000-0000-0000-000000000002','55100000-0000-0000-0000-000000000002');
            INSERT INTO inventory.StockReservations VALUES
                ('55300000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000001','55100000-0000-0000-0000-000000000001');
            """);

        // Valid rows prove the approved same-batch tuple is accepted.
        await database.ExecuteAsync("""
            INSERT INTO inventory.InventoryBalances VALUES
                ('55400000-0000-0000-0000-000000000001','55200000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000001','55100000-0000-0000-0000-000000000001');
            INSERT INTO inventory.InventoryMovementLines VALUES
                ('55500000-0000-0000-0000-000000000001','55200000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000001','55100000-0000-0000-0000-000000000001');
            INSERT INTO inventory.StockReservationAllocations VALUES
                ('55600000-0000-0000-0000-000000000001','55300000-0000-0000-0000-000000000001','55200000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000001','55100000-0000-0000-0000-000000000001');
            INSERT INTO inventory.StockTransferReceiptLines VALUES
                ('55700000-0000-0000-0000-000000000001','55200000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000001','55100000-0000-0000-0000-000000000001');
            """);

        // Existing batch with a different product/unit tuple must fail for every dependent.
        await AssertFkFailure(database, """
            INSERT INTO inventory.InventoryBalances VALUES
                ('55400000-0000-0000-0000-000000000011','55200000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000002','55100000-0000-0000-0000-000000000002');
            """);
        await AssertFkFailure(database, """
            INSERT INTO inventory.InventoryMovementLines VALUES
                ('55500000-0000-0000-0000-000000000011','55200000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000002','55100000-0000-0000-0000-000000000002');
            """);
        await AssertFkFailure(database, """
            INSERT INTO inventory.StockReservationAllocations VALUES
                ('55600000-0000-0000-0000-000000000011','55300000-0000-0000-0000-000000000001','55200000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000002','55100000-0000-0000-0000-000000000002');
            """);
        await AssertFkFailure(database, """
            INSERT INTO inventory.StockTransferReceiptLines VALUES
                ('55700000-0000-0000-0000-000000000011','55200000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000002','55100000-0000-0000-0000-000000000002');
            """);

        // Reservation allocation must also match its own reservation's Product/Unit tuple.
        await AssertFkFailure(database, """
            INSERT INTO inventory.StockReservationAllocations VALUES
                ('55600000-0000-0000-0000-000000000012','55300000-0000-0000-0000-000000000001','55200000-0000-0000-0000-000000000001','55000000-0000-0000-0000-000000000002','55100000-0000-0000-0000-000000000002');
            """);

        await AssertFkFailure(database, """
            DELETE FROM inventory.InventoryBatches WHERE InventoryBatchId='55200000-0000-0000-0000-000000000001';
            """);
        await AssertFkFailure(database, """
            DELETE FROM inventory.StockReservations WHERE StockReservationId='55300000-0000-0000-0000-000000000001';
            """);

        var fks = await database.QueryAsync("""
            SELECT fk.name AS ForeignKeyName, fk.delete_referential_action_desc AS DeleteAction,
                   fk.is_disabled AS IsDisabled, fk.is_not_trusted AS IsNotTrusted
            FROM sys.foreign_keys fk
            WHERE OBJECT_SCHEMA_NAME(fk.parent_object_id)=N'inventory'
              AND fk.name IN
              (N'FK_InventoryBalances_InventoryBatches_Batch_Product_Unit',
               N'FK_InventoryMovementLines_InventoryBatches_Batch_Product_Unit',
               N'FK_StockReservationAllocations_StockReservations_Reservation_Product_Unit',
               N'FK_StockReservationAllocations_InventoryBatches_Batch_Product_Unit',
               N'FK_StockTransferReceiptLines_InventoryBatches_Batch_Product_Unit');
            """);
        var expected = new[]
        {
            "FK_InventoryBalances_InventoryBatches_Batch_Product_Unit",
            "FK_InventoryMovementLines_InventoryBatches_Batch_Product_Unit",
            "FK_StockReservationAllocations_StockReservations_Reservation_Product_Unit",
            "FK_StockReservationAllocations_InventoryBatches_Batch_Product_Unit",
            "FK_StockTransferReceiptLines_InventoryBatches_Batch_Product_Unit"
        };
        Assert.Equal(expected.OrderBy(x => x), fks.Select(x => Assert.IsType<string>(x["ForeignKeyName"])).OrderBy(x => x).ToArray());
        Assert.All(fks, fk =>
        {
            Assert.Equal("NO_ACTION", fk["DeleteAction"]?.ToString());
            Assert.Equal(false, fk["IsDisabled"]);
            Assert.Equal(false, fk["IsNotTrusted"]);
        });

        var tupleColumns = await database.QueryAsync("""
            SELECT fk.name AS ForeignKeyName,
                   STRING_AGG(pc.name, N',') WITHIN GROUP (ORDER BY fkc.constraint_column_id) AS DependentColumns,
                   STRING_AGG(rc.name, N',') WITHIN GROUP (ORDER BY fkc.constraint_column_id) AS PrincipalColumns
            FROM sys.foreign_keys fk
            JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id=fk.object_id
            JOIN sys.columns pc ON pc.object_id=fkc.parent_object_id AND pc.column_id=fkc.parent_column_id
            JOIN sys.columns rc ON rc.object_id=fkc.referenced_object_id AND rc.column_id=fkc.referenced_column_id
            WHERE fk.name IN
            (N'FK_InventoryBalances_InventoryBatches_Batch_Product_Unit',
             N'FK_InventoryMovementLines_InventoryBatches_Batch_Product_Unit',
             N'FK_StockReservationAllocations_StockReservations_Reservation_Product_Unit',
             N'FK_StockReservationAllocations_InventoryBatches_Batch_Product_Unit',
             N'FK_StockTransferReceiptLines_InventoryBatches_Batch_Product_Unit')
            GROUP BY fk.name;
            """);
        Assert.Equal(5, tupleColumns.Count);
        foreach (var row in tupleColumns)
        {
            var isReservation = row["ForeignKeyName"]?.ToString() == "FK_StockReservationAllocations_StockReservations_Reservation_Product_Unit";
            var tuple = isReservation ? "StockReservationId,ProductId,ProductUnitId" : "InventoryBatchId,ProductId,ProductUnitId";
            Assert.Equal(tuple, row["DependentColumns"]?.ToString());
            Assert.Equal(tuple, row["PrincipalColumns"]?.ToString());
        }
    }

    private static async Task AssertFkFailure(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private const string SchemaSql = """
        CREATE TABLE catalog.Products
        (ProductId uniqueidentifier NOT NULL CONSTRAINT PK_BatchTuple_Products PRIMARY KEY);
        CREATE TABLE catalog.ProductUnits
        (ProductId uniqueidentifier NOT NULL, ProductUnitId uniqueidentifier NOT NULL,
         CONSTRAINT PK_BatchTuple_ProductUnits PRIMARY KEY(ProductId,ProductUnitId),
         CONSTRAINT FK_BatchTuple_ProductUnits_Products FOREIGN KEY(ProductId) REFERENCES catalog.Products(ProductId) ON DELETE NO ACTION);

        CREATE TABLE inventory.InventoryBatches
        (InventoryBatchId uniqueidentifier NOT NULL CONSTRAINT PK_BatchTuple_Batches PRIMARY KEY,
         ProductId uniqueidentifier NOT NULL, ProductUnitId uniqueidentifier NOT NULL,
         CONSTRAINT AK_InventoryBatches_Batch_Product_Unit UNIQUE(InventoryBatchId,ProductId,ProductUnitId),
         CONSTRAINT FK_BatchTuple_Batches_Products FOREIGN KEY(ProductId) REFERENCES catalog.Products(ProductId) ON DELETE NO ACTION,
         CONSTRAINT FK_BatchTuple_Batches_ProductUnits FOREIGN KEY(ProductId,ProductUnitId) REFERENCES catalog.ProductUnits(ProductId,ProductUnitId) ON DELETE NO ACTION);

        CREATE TABLE inventory.StockReservations
        (StockReservationId uniqueidentifier NOT NULL CONSTRAINT PK_BatchTuple_Reservations PRIMARY KEY,
         ProductId uniqueidentifier NOT NULL, ProductUnitId uniqueidentifier NOT NULL,
         CONSTRAINT AK_StockReservations_Reservation_Product_Unit UNIQUE(StockReservationId,ProductId,ProductUnitId));

        CREATE TABLE inventory.InventoryBalances
        (InventoryBalanceId uniqueidentifier NOT NULL CONSTRAINT PK_BatchTuple_Balances PRIMARY KEY,
         InventoryBatchId uniqueidentifier NOT NULL, ProductId uniqueidentifier NOT NULL, ProductUnitId uniqueidentifier NOT NULL,
         CONSTRAINT FK_InventoryBalances_InventoryBatches_Batch_Product_Unit FOREIGN KEY(InventoryBatchId,ProductId,ProductUnitId)
             REFERENCES inventory.InventoryBatches(InventoryBatchId,ProductId,ProductUnitId) ON DELETE NO ACTION);

        CREATE TABLE inventory.InventoryMovementLines
        (InventoryMovementLineId uniqueidentifier NOT NULL CONSTRAINT PK_BatchTuple_MovementLines PRIMARY KEY,
         InventoryBatchId uniqueidentifier NOT NULL, ProductId uniqueidentifier NOT NULL, ProductUnitId uniqueidentifier NOT NULL,
         CONSTRAINT FK_InventoryMovementLines_InventoryBatches_Batch_Product_Unit FOREIGN KEY(InventoryBatchId,ProductId,ProductUnitId)
             REFERENCES inventory.InventoryBatches(InventoryBatchId,ProductId,ProductUnitId) ON DELETE NO ACTION);

        CREATE TABLE inventory.StockReservationAllocations
        (StockReservationAllocationId uniqueidentifier NOT NULL CONSTRAINT PK_BatchTuple_Allocations PRIMARY KEY,
         StockReservationId uniqueidentifier NOT NULL, InventoryBatchId uniqueidentifier NOT NULL,
         ProductId uniqueidentifier NOT NULL, ProductUnitId uniqueidentifier NOT NULL,
         CONSTRAINT FK_StockReservationAllocations_StockReservations_Reservation_Product_Unit FOREIGN KEY(StockReservationId,ProductId,ProductUnitId)
             REFERENCES inventory.StockReservations(StockReservationId,ProductId,ProductUnitId) ON DELETE NO ACTION,
         CONSTRAINT FK_StockReservationAllocations_InventoryBatches_Batch_Product_Unit FOREIGN KEY(InventoryBatchId,ProductId,ProductUnitId)
             REFERENCES inventory.InventoryBatches(InventoryBatchId,ProductId,ProductUnitId) ON DELETE NO ACTION);

        CREATE TABLE inventory.StockTransferReceiptLines
        (StockTransferReceiptLineId uniqueidentifier NOT NULL CONSTRAINT PK_BatchTuple_ReceiptLines PRIMARY KEY,
         InventoryBatchId uniqueidentifier NOT NULL, ProductId uniqueidentifier NOT NULL, ProductUnitId uniqueidentifier NOT NULL,
         CONSTRAINT FK_StockTransferReceiptLines_InventoryBatches_Batch_Product_Unit FOREIGN KEY(InventoryBatchId,ProductId,ProductUnitId)
             REFERENCES inventory.InventoryBatches(InventoryBatchId,ProductId,ProductUnitId) ON DELETE NO ACTION);
        """;
}
