using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يثبت أن نسخة SupplierReturnLines في Central تشير إلى نفس دفعة Branch الأصلية
/// وإيصالها ومنتجها ووحدتها عبر FK محلي إلى Central InventoryBatches projection.
/// لا يوجد FK عابر لقواعد البيانات.
/// </summary>
public sealed class CentralSupplierReturnBatchProvenanceFkTests
{
    private static readonly Guid BranchId = Guid.Parse("b6100000-0000-0000-0000-000000000001");
    private static readonly Guid BatchId = Guid.Parse("b6200000-0000-0000-0000-000000000001");
    private static readonly Guid ReceiptLineId = Guid.Parse("b6300000-0000-0000-0000-000000000001");
    private static readonly Guid ProductId = Guid.Parse("b6400000-0000-0000-0000-000000000001");
    private static readonly Guid ProductUnitId = Guid.Parse("b6500000-0000-0000-0000-000000000001");
    private static readonly Guid CentralBatchId = Guid.Parse("b6600000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Central_supplier_return_line_must_reference_exact_source_batch_receipt_product_and_unit()
    {
        await using var db = await CreateAsync();

        await db.ExecuteAsync($"""
            INSERT catalog.Products (ProductId) VALUES ('{ProductId}');
            INSERT catalog.ProductUnits (ProductId, ProductUnitId) VALUES ('{ProductId}', '{ProductUnitId}');

            INSERT inventory.InventoryBatches
              (CentralInventoryBatchId, SourceBranchId, SourceRecordId, SourcePurchaseReceiptLineId,
               ProductId, ProductUnitId)
            VALUES
              ('{CentralBatchId}', '{BranchId}', '{BatchId}', '{ReceiptLineId}', '{ProductId}', '{ProductUnitId}');

            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, SourceBranchId, InventoryBatchId, PurchaseReceiptLineId,
               ProductId, ProductUnitId)
            VALUES
              ('b6700000-0000-0000-0000-000000000001', '{BranchId}', '{BatchId}',
               '{ReceiptLineId}', '{ProductId}', '{ProductUnitId}');
            """);

        await AssertForeignKeyViolationAsync(db, $"""
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, SourceBranchId, InventoryBatchId, PurchaseReceiptLineId,
               ProductId, ProductUnitId)
            VALUES
              ('b6700000-0000-0000-0000-000000000002', '{BranchId}', '{BatchId}',
               'b6300000-0000-0000-0000-000000000099', '{ProductId}', '{ProductUnitId}');
            """);

        await AssertForeignKeyViolationAsync(db, $"""
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, SourceBranchId, InventoryBatchId, PurchaseReceiptLineId,
               ProductId, ProductUnitId)
            VALUES
              ('b6700000-0000-0000-0000-000000000003', '{BranchId}', '{BatchId}',
               '{ReceiptLineId}', 'b6400000-0000-0000-0000-000000000099', '{ProductUnitId}');
            """);

        await AssertForeignKeyViolationAsync(db, $"""
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, SourceBranchId, InventoryBatchId, PurchaseReceiptLineId,
               ProductId, ProductUnitId)
            VALUES
              ('b6700000-0000-0000-0000-000000000004', '{BranchId}', '{BatchId}',
               '{ReceiptLineId}', '{ProductId}', 'b6500000-0000-0000-0000-000000000099');
            """);

        await AssertForeignKeyViolationAsync(db, $"""
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, SourceBranchId, InventoryBatchId, PurchaseReceiptLineId,
               ProductId, ProductUnitId)
            VALUES
              ('b6700000-0000-0000-0000-000000000005',
               'b6100000-0000-0000-0000-000000000099', '{BatchId}',
               '{ReceiptLineId}', '{ProductId}', '{ProductUnitId}');
            """);

        await AssertForeignKeyViolationAsync(db, $"""
            DELETE inventory.InventoryBatches WHERE CentralInventoryBatchId='{CentralBatchId}';
            """);

        await AssertCompositeFkCatalogAsync(db);
        await AssertAlternateKeyCatalogAsync(db);
        await AssertCompositeKeyOrderAsync(db);
    }

    [Fact]
    public async Task Branch_supplier_return_line_must_reference_exact_batch_receipt_product_and_unit()
    {
        await using var db = await SqlServer2025TestDatabase.CreateAsync("BranchSupplierReturnBatchProvenance");
        Assert.StartsWith("17.", db.ProductVersion);
        await db.ExecuteAsync("CREATE SCHEMA catalog;");
        await db.ExecuteAsync("CREATE SCHEMA inventory;");
        await db.ExecuteAsync("CREATE SCHEMA procurement;");
        await db.ExecuteAsync(BranchSchema);

        await db.ExecuteAsync($"""
            INSERT catalog.Products (ProductId) VALUES ('{ProductId}');
            INSERT catalog.ProductUnits (ProductId, ProductUnitId) VALUES ('{ProductId}', '{ProductUnitId}');
            INSERT inventory.InventoryBatches
              (InventoryBatchId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)
            VALUES ('{BatchId}', '{ReceiptLineId}', '{ProductId}', '{ProductUnitId}');
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)
            VALUES
              ('b6800000-0000-0000-0000-000000000001', '{BatchId}', '{ReceiptLineId}', '{ProductId}', '{ProductUnitId}');
            """);

        await AssertForeignKeyViolationAsync(db, $"""
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)
            VALUES
              ('b6800000-0000-0000-0000-000000000002', '{BatchId}',
               'b6300000-0000-0000-0000-000000000099', '{ProductId}', '{ProductUnitId}');
            """);

        await AssertForeignKeyViolationAsync(db, $"""
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)
            VALUES
              ('b6800000-0000-0000-0000-000000000003', '{BatchId}',
               '{ReceiptLineId}', 'b6400000-0000-0000-0000-000000000099', '{ProductUnitId}');
            """);

        await AssertForeignKeyViolationAsync(db, $"""
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)
            VALUES
              ('b6800000-0000-0000-0000-000000000004', '{BatchId}',
               '{ReceiptLineId}', '{ProductId}', 'b6500000-0000-0000-0000-000000000099');
            """);

        await AssertForeignKeyViolationAsync(db, $"""
            DELETE inventory.InventoryBatches WHERE InventoryBatchId='{BatchId}';
            """);

        var foreignKeys = await db.QueryAsync("""
            SELECT fk.delete_referential_action_desc AS DeleteAction,
                   fk.is_disabled AS IsDisabled,
                   fk.is_not_trusted AS IsNotTrusted,
                   i.name AS ReferencedIndexName
            FROM sys.foreign_keys fk
            JOIN sys.indexes i
              ON i.object_id=fk.referenced_object_id AND i.index_id=fk.key_index_id
            WHERE fk.name='FK_SupplierReturnLines_Batch_Receipt_Product_Unit';
            """);
        var fk = Assert.Single(foreignKeys);
        Assert.Equal("NO_ACTION", fk["DeleteAction"]?.ToString());
        Assert.False(Convert.ToBoolean(fk["IsDisabled"]));
        Assert.False(Convert.ToBoolean(fk["IsNotTrusted"]));
        Assert.Equal("AK_InventoryBatches_Batch_Receipt_Product_Unit", fk["ReferencedIndexName"]?.ToString());

        var alternateKeys = await db.QueryAsync("""
            SELECT kc.type AS KeyType, i.is_unique AS IsUnique
            FROM sys.key_constraints kc
            JOIN sys.indexes i ON i.object_id=kc.parent_object_id AND i.index_id=kc.unique_index_id
            WHERE kc.name='AK_InventoryBatches_Batch_Receipt_Product_Unit';
            """);
        var key = Assert.Single(alternateKeys);
        Assert.Equal("UQ", key["KeyType"]?.ToString());
        Assert.True(Convert.ToBoolean(key["IsUnique"]));

        var keyColumns = await db.QueryAsync("""
            SELECT c.name AS ColumnName
            FROM sys.key_constraints kc
            JOIN sys.index_columns ic ON ic.object_id=kc.parent_object_id AND ic.index_id=kc.unique_index_id
            JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
            WHERE kc.name='AK_InventoryBatches_Batch_Receipt_Product_Unit'
              AND ic.key_ordinal > 0
            ORDER BY ic.key_ordinal;
            """);
        Assert.Equal(
            new[] { "InventoryBatchId", "SourcePurchaseReceiptLineId", "ProductId", "ProductUnitId" },
            keyColumns.Select(row => Convert.ToString(row["ColumnName"]) ?? string.Empty).ToArray());
    }

    private const string BranchSchema = """
        CREATE TABLE catalog.Products
        (
            ProductId uniqueidentifier NOT NULL CONSTRAINT PK_BranchProducts PRIMARY KEY
        );

        CREATE TABLE catalog.ProductUnits
        (
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT PK_BranchProductUnits PRIMARY KEY (ProductId, ProductUnitId),
            CONSTRAINT FK_BranchProductUnits_Product FOREIGN KEY (ProductId)
                REFERENCES catalog.Products(ProductId) ON DELETE NO ACTION
        );

        CREATE TABLE inventory.InventoryBatches
        (
            InventoryBatchId uniqueidentifier NOT NULL CONSTRAINT PK_BranchInventoryBatches PRIMARY KEY,
            SourcePurchaseReceiptLineId uniqueidentifier NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_BranchInventoryBatches_ProductUnit FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits(ProductId, ProductUnitId) ON DELETE NO ACTION,
            CONSTRAINT AK_InventoryBatches_Batch_Receipt_Product_Unit
                UNIQUE (InventoryBatchId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)
        );

        CREATE TABLE procurement.SupplierReturnLines
        (
            SupplierReturnLineId uniqueidentifier NOT NULL CONSTRAINT PK_BranchSupplierReturnLines PRIMARY KEY,
            InventoryBatchId uniqueidentifier NOT NULL,
            PurchaseReceiptLineId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_SupplierReturnLines_Batch_Receipt_Product_Unit
                FOREIGN KEY (InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)
                REFERENCES inventory.InventoryBatches
                  (InventoryBatchId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_BranchSupplierReturnLines_ProductUnit FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits(ProductId, ProductUnitId) ON DELETE NO ACTION
        );
        """;

    private static async Task<SqlServer2025TestDatabase> CreateAsync()
    {
        var db = await SqlServer2025TestDatabase.CreateAsync("CentralSupplierReturnBatchProvenance");
        Assert.StartsWith("17.", db.ProductVersion);
        await db.ExecuteAsync("CREATE SCHEMA catalog;");
        await db.ExecuteAsync("CREATE SCHEMA inventory;");
        await db.ExecuteAsync("CREATE SCHEMA procurement;");
        await db.ExecuteAsync(Schema);
        return db;
    }

    private static async Task AssertForeignKeyViolationAsync(SqlServer2025TestDatabase db, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => db.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private static async Task AssertCompositeFkCatalogAsync(SqlServer2025TestDatabase db)
    {
        var rows = await db.QueryAsync("""
            SELECT fk.delete_referential_action_desc AS DeleteAction,
                   fk.is_disabled AS IsDisabled,
                   fk.is_not_trusted AS IsNotTrusted,
                   i.name AS ReferencedIndexName,
                   i.is_unique AS IsUnique,
                   i.has_filter AS HasFilter
            FROM sys.foreign_keys fk
            JOIN sys.indexes i
              ON i.object_id=fk.referenced_object_id AND i.index_id=fk.key_index_id
            WHERE fk.name='FK_SupplierReturnLines_CentralBatch_Receipt_Product_Unit';
            """);
        var row = Assert.Single(rows);
        Assert.Equal("NO_ACTION", row["DeleteAction"]?.ToString());
        Assert.False(Convert.ToBoolean(row["IsDisabled"]));
        Assert.False(Convert.ToBoolean(row["IsNotTrusted"]));
        Assert.Equal("UX_InventoryBatches_SourceReceiptProvenance", row["ReferencedIndexName"]?.ToString());
        Assert.True(Convert.ToBoolean(row["IsUnique"]));
        Assert.False(Convert.ToBoolean(row["HasFilter"]));
    }

    private static async Task AssertAlternateKeyCatalogAsync(SqlServer2025TestDatabase db)
    {
        var rows = await db.QueryAsync("""
            SELECT i.is_unique AS IsUnique, i.has_filter AS HasFilter, i.is_disabled AS IsDisabled
            FROM sys.indexes i
            WHERE i.object_id=OBJECT_ID(N'inventory.InventoryBatches')
              AND i.name=N'UX_InventoryBatches_SourceReceiptProvenance';
            """);
        var row = Assert.Single(rows);
        Assert.True(Convert.ToBoolean(row["IsUnique"]));
        Assert.False(Convert.ToBoolean(row["HasFilter"]));
        Assert.False(Convert.ToBoolean(row["IsDisabled"]));
    }

    private static async Task AssertCompositeKeyOrderAsync(SqlServer2025TestDatabase db)
    {
        var rows = await db.QueryAsync("""
            SELECT c.name AS ColumnName
            FROM sys.indexes i
            JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
            JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
            WHERE i.object_id=OBJECT_ID(N'inventory.InventoryBatches')
              AND i.name=N'UX_InventoryBatches_SourceReceiptProvenance'
              AND ic.key_ordinal > 0
            ORDER BY ic.key_ordinal;
            """);
        Assert.Equal(
            new[] { "SourceBranchId", "SourceRecordId", "SourcePurchaseReceiptLineId", "ProductId", "ProductUnitId" },
            rows.Select(row => Convert.ToString(row["ColumnName"]) ?? string.Empty).ToArray());
    }

    private const string Schema = """
        CREATE TABLE catalog.Products
        (
            ProductId uniqueidentifier NOT NULL CONSTRAINT PK_CentralProducts PRIMARY KEY
        );

        CREATE TABLE catalog.ProductUnits
        (
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT PK_CentralProductUnits PRIMARY KEY (ProductId, ProductUnitId),
            CONSTRAINT FK_CentralProductUnits_Product FOREIGN KEY (ProductId)
                REFERENCES catalog.Products(ProductId) ON DELETE NO ACTION
        );

        CREATE TABLE inventory.InventoryBatches
        (
            CentralInventoryBatchId uniqueidentifier NOT NULL CONSTRAINT PK_CentralInventoryBatches PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            SourcePurchaseReceiptLineId uniqueidentifier NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_CentralInventoryBatches_ProductUnit FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits(ProductId, ProductUnitId) ON DELETE NO ACTION,
            CONSTRAINT UQ_InventoryBatches_SourceIdentity UNIQUE (SourceBranchId, SourceRecordId)
        );

        CREATE UNIQUE INDEX UX_InventoryBatches_SourceReceiptProvenance
            ON inventory.InventoryBatches
              (SourceBranchId, SourceRecordId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId);

        CREATE TABLE procurement.SupplierReturnLines
        (
            SupplierReturnLineId uniqueidentifier NOT NULL CONSTRAINT PK_CentralSupplierReturnLines PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            InventoryBatchId uniqueidentifier NOT NULL,
            PurchaseReceiptLineId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_SupplierReturnLines_CentralBatch_Receipt_Product_Unit
                FOREIGN KEY (SourceBranchId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)
                REFERENCES inventory.InventoryBatches
                  (SourceBranchId, SourceRecordId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_CentralSupplierReturnLines_ProductUnit FOREIGN KEY (ProductId, ProductUnitId)
                REFERENCES catalog.ProductUnits(ProductId, ProductUnitId) ON DELETE NO ACTION
        );
        """;
}
