using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات فهارس provenance الفريدة ذات المرشح لدفعات المخزون في Branch وCentral.
/// Proves one-to-zero-or-one receipt/transfer/variance provenance without cross-Branch collisions.
/// These are isolated SQL Server 2025 DDL contracts, not production deployment evidence.
/// </summary>
public sealed class InventoryBatchProvenanceFilteredUniqueIndexTests
{
    [Fact]
    public async Task Branch_Batch_Provenance_Indexes_Allow_Null_And_Reject_Duplicate_NonNull_Sources()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchInventoryBatchProvenance");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync(BranchSchemaSql);

        await database.ExecuteAsync("""
            INSERT INTO inventory.InventoryBatches
                (InventoryBatchId, SourcePurchaseReceiptLineId, SourceStockTransferReceiptLineId,
                 SourceStocktakeVarianceDecisionAllocationId)
            VALUES
                ('67000000-0000-0000-0000-000000000001', NULL, NULL, NULL),
                ('67000000-0000-0000-0000-000000000002', NULL, NULL, NULL),
                ('67000000-0000-0000-0000-000000000003',
                 '67100000-0000-0000-0000-000000000001',
                 '67200000-0000-0000-0000-000000000001',
                 '67300000-0000-0000-0000-000000000001');
            """);

        await AssertUniqueViolationAsync(database, """
            INSERT INTO inventory.InventoryBatches
                (InventoryBatchId, SourcePurchaseReceiptLineId)
            VALUES ('67000000-0000-0000-0000-000000000011',
                    '67100000-0000-0000-0000-000000000001');
            """);
        await AssertUniqueViolationAsync(database, """
            INSERT INTO inventory.InventoryBatches
                (InventoryBatchId, SourceStockTransferReceiptLineId)
            VALUES ('67000000-0000-0000-0000-000000000012',
                    '67200000-0000-0000-0000-000000000001');
            """);
        await AssertUniqueViolationAsync(database, """
            INSERT INTO inventory.InventoryBatches
                (InventoryBatchId, SourceStocktakeVarianceDecisionAllocationId)
            VALUES ('67000000-0000-0000-0000-000000000013',
                    '67300000-0000-0000-0000-000000000001');
            """);

        await AssertFilteredUniqueIndexesAsync(database, new[]
        {
            "UX_BranchInventoryBatches_SourcePurchaseReceiptLine",
            "UX_BranchInventoryBatches_SourceStockTransferReceiptLine",
            "UX_BranchInventoryBatches_SourceStocktakeVarianceDecisionAllocation"
        });
    }

    [Fact]
    public async Task Central_Batch_Provenance_Indexes_Are_Branch_Scoped_And_Reject_Duplicates_Within_One_Branch()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralInventoryBatchProvenance");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync(CentralSchemaSql);

        await database.ExecuteAsync("""
            INSERT INTO inventory.InventoryBatches
                (CentralInventoryBatchId, SourceBranchId, SourcePurchaseReceiptLineId,
                 SourceStockTransferReceiptLineId, SourceStocktakeVarianceDecisionAllocationId)
            VALUES
                ('68000000-0000-0000-0000-000000000001', '68100000-0000-0000-0000-000000000001',
                 NULL, NULL, NULL),
                ('68000000-0000-0000-0000-000000000002', '68100000-0000-0000-0000-000000000001',
                 NULL, NULL, NULL),
                ('68000000-0000-0000-0000-000000000003', '68100000-0000-0000-0000-000000000001',
                 '68200000-0000-0000-0000-000000000001',
                 '68300000-0000-0000-0000-000000000001',
                 '68400000-0000-0000-0000-000000000001'),
                ('68000000-0000-0000-0000-000000000004', '68100000-0000-0000-0000-000000000002',
                 '68200000-0000-0000-0000-000000000001',
                 '68300000-0000-0000-0000-000000000001',
                 '68400000-0000-0000-0000-000000000001');
            """);

        await AssertUniqueViolationAsync(database, """
            INSERT INTO inventory.InventoryBatches
                (CentralInventoryBatchId, SourceBranchId, SourcePurchaseReceiptLineId)
            VALUES ('68000000-0000-0000-0000-000000000011',
                    '68100000-0000-0000-0000-000000000001',
                    '68200000-0000-0000-0000-000000000001');
            """);
        await AssertUniqueViolationAsync(database, """
            INSERT INTO inventory.InventoryBatches
                (CentralInventoryBatchId, SourceBranchId, SourceStockTransferReceiptLineId)
            VALUES ('68000000-0000-0000-0000-000000000012',
                    '68100000-0000-0000-0000-000000000001',
                    '68300000-0000-0000-0000-000000000001');
            """);
        await AssertUniqueViolationAsync(database, """
            INSERT INTO inventory.InventoryBatches
                (CentralInventoryBatchId, SourceBranchId, SourceStocktakeVarianceDecisionAllocationId)
            VALUES ('68000000-0000-0000-0000-000000000013',
                    '68100000-0000-0000-0000-000000000001',
                    '68400000-0000-0000-0000-000000000001');
            """);

        await AssertFilteredUniqueIndexesAsync(database, new[]
        {
            "UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine",
            "UX_InventoryBatches_SourceBranch_SourceStockTransferReceiptLine",
            "UX_InventoryBatches_SourceBranch_SourceStocktakeVarianceDecisionAllocation"
        });
    }

    private static async Task AssertFilteredUniqueIndexesAsync(SqlServer2025TestDatabase database, string[] expectedNames)
    {
        var indexes = await database.QueryAsync("""
            SELECT i.name, i.is_unique, i.has_filter, i.filter_definition
            FROM sys.indexes AS i
            WHERE i.object_id = OBJECT_ID(N'inventory.InventoryBatches')
              AND i.name IN
              (
                N'UX_BranchInventoryBatches_SourcePurchaseReceiptLine',
                N'UX_BranchInventoryBatches_SourceStockTransferReceiptLine',
                N'UX_BranchInventoryBatches_SourceStocktakeVarianceDecisionAllocation',
                N'UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine',
                N'UX_InventoryBatches_SourceBranch_SourceStockTransferReceiptLine',
                N'UX_InventoryBatches_SourceBranch_SourceStocktakeVarianceDecisionAllocation'
              );
            """);

        Assert.Equal(expectedNames.OrderBy(x => x),
            indexes.Select(row => Assert.IsType<string>(row["name"])).OrderBy(x => x).ToArray());
        Assert.All(indexes, row =>
        {
            Assert.Equal(true, row["is_unique"]);
            Assert.Equal(true, row["has_filter"]);
            Assert.Contains("IS NOT NULL", row["filter_definition"]?.ToString(), StringComparison.OrdinalIgnoreCase);
        });
    }

    private static async Task AssertUniqueViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.True(exception.Number is 2601 or 2627, $"Expected unique violation, got SQL error {exception.Number}.");
    }

    private const string BranchSchemaSql = """
        CREATE TABLE inventory.InventoryBatches
        (
            InventoryBatchId uniqueidentifier NOT NULL CONSTRAINT PK_BranchBatchProvenance PRIMARY KEY,
            SourcePurchaseReceiptLineId uniqueidentifier NULL,
            SourceStockTransferReceiptLineId uniqueidentifier NULL,
            SourceStocktakeVarianceDecisionAllocationId uniqueidentifier NULL
        );
        CREATE UNIQUE INDEX UX_BranchInventoryBatches_SourcePurchaseReceiptLine
            ON inventory.InventoryBatches(SourcePurchaseReceiptLineId)
            WHERE SourcePurchaseReceiptLineId IS NOT NULL;
        CREATE UNIQUE INDEX UX_BranchInventoryBatches_SourceStockTransferReceiptLine
            ON inventory.InventoryBatches(SourceStockTransferReceiptLineId)
            WHERE SourceStockTransferReceiptLineId IS NOT NULL;
        CREATE UNIQUE INDEX UX_BranchInventoryBatches_SourceStocktakeVarianceDecisionAllocation
            ON inventory.InventoryBatches(SourceStocktakeVarianceDecisionAllocationId)
            WHERE SourceStocktakeVarianceDecisionAllocationId IS NOT NULL;
        """;

    private const string CentralSchemaSql = """
        CREATE TABLE inventory.InventoryBatches
        (
            CentralInventoryBatchId uniqueidentifier NOT NULL CONSTRAINT PK_CentralBatchProvenance PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourcePurchaseReceiptLineId uniqueidentifier NULL,
            SourceStockTransferReceiptLineId uniqueidentifier NULL,
            SourceStocktakeVarianceDecisionAllocationId uniqueidentifier NULL
        );
        CREATE UNIQUE INDEX UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine
            ON inventory.InventoryBatches(SourceBranchId, SourcePurchaseReceiptLineId)
            WHERE SourcePurchaseReceiptLineId IS NOT NULL;
        CREATE UNIQUE INDEX UX_InventoryBatches_SourceBranch_SourceStockTransferReceiptLine
            ON inventory.InventoryBatches(SourceBranchId, SourceStockTransferReceiptLineId)
            WHERE SourceStockTransferReceiptLineId IS NOT NULL;
        CREATE UNIQUE INDEX UX_InventoryBatches_SourceBranch_SourceStocktakeVarianceDecisionAllocation
            ON inventory.InventoryBatches(SourceBranchId, SourceStocktakeVarianceDecisionAllocationId)
            WHERE SourceStocktakeVarianceDecisionAllocationId IS NOT NULL;
        """;
}
