using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات F-43-01: يثبت كل مخزن بيانات علاقة SupplierReturns المحلية بإيصال الاستلام.
/// لا ينشئ أي FK عابر لقواعد البيانات.
/// </summary>
public sealed class ProcurementSupplierReturnReceiptFkTests
{
    [Theory]
    [InlineData("BranchSupplierReturnReceiptFk")]
    [InlineData("CentralSupplierReturnReceiptFk")]
    public async Task Supplier_Return_Must_Reference_Local_Receipt_With_No_Action_Delete(string databasePrefix)
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync(databasePrefix);
        Assert.StartsWith("17.", database.ProductVersion);

        await database.ExecuteAsync("CREATE SCHEMA procurement;");
        await database.ExecuteAsync(ReceiptAndReturnSchemaSql);

        var foreignKeys = await database.QueryAsync("""
            SELECT fk.name AS ForeignKeyName,
                   fk.delete_referential_action_desc AS DeleteAction,
                   fk.is_disabled AS IsDisabled,
                   fk.is_not_trusted AS IsNotTrusted,
                   OBJECT_SCHEMA_NAME(fk.parent_object_id) AS DependentSchema,
                   OBJECT_NAME(fk.parent_object_id) AS DependentTable,
                   OBJECT_SCHEMA_NAME(fk.referenced_object_id) AS PrincipalSchema,
                   OBJECT_NAME(fk.referenced_object_id) AS PrincipalTable
            FROM sys.foreign_keys AS fk
            WHERE fk.name = N'FK_SupplierReturns_PurchaseReceipts_PurchaseReceiptId';
            """);

        var foreignKey = Assert.Single(foreignKeys);
        Assert.Equal("NO_ACTION", foreignKey["DeleteAction"]?.ToString());
        Assert.Equal(false, foreignKey["IsDisabled"]);
        Assert.Equal(false, foreignKey["IsNotTrusted"]);
        Assert.Equal("procurement", foreignKey["DependentSchema"]?.ToString());
        Assert.Equal("SupplierReturns", foreignKey["DependentTable"]?.ToString());
        Assert.Equal("procurement", foreignKey["PrincipalSchema"]?.ToString());
        Assert.Equal("PurchaseReceipts", foreignKey["PrincipalTable"]?.ToString());

        await database.ExecuteAsync("""
            INSERT INTO procurement.PurchaseReceipts (PurchaseReceiptId)
            VALUES ('10000000-0000-0000-0000-000000000001');

            INSERT INTO procurement.SupplierReturns (SupplierReturnId, PurchaseReceiptId)
            VALUES ('20000000-0000-0000-0000-000000000001',
                    '10000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO procurement.SupplierReturns (SupplierReturnId, PurchaseReceiptId)
            VALUES ('20000000-0000-0000-0000-000000000002',
                    '10000000-0000-0000-0000-000000000099');
            """);

        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM procurement.PurchaseReceipts
            WHERE PurchaseReceiptId = '10000000-0000-0000-0000-000000000001';
            """);

        var preservedReceipt = await database.QueryAsync("""
            SELECT r.PurchaseReceiptId
            FROM procurement.SupplierReturns AS sr
            INNER JOIN procurement.PurchaseReceipts AS r
                ON r.PurchaseReceiptId = sr.PurchaseReceiptId
            WHERE sr.SupplierReturnId = '20000000-0000-0000-0000-000000000001';
            """);
        Assert.Single(preservedReceipt);
        Assert.Equal(
            Guid.Parse("10000000-0000-0000-0000-000000000001"),
            preservedReceipt[0]["PurchaseReceiptId"]);
    }

    private static async Task AssertForeignKeyViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private const string ReceiptAndReturnSchemaSql = """
        CREATE TABLE procurement.PurchaseReceipts
        (
            PurchaseReceiptId uniqueidentifier NOT NULL
                CONSTRAINT PK_PurchaseReceipts PRIMARY KEY
        );

        CREATE TABLE procurement.SupplierReturns
        (
            SupplierReturnId uniqueidentifier NOT NULL
                CONSTRAINT PK_SupplierReturns PRIMARY KEY,
            PurchaseReceiptId uniqueidentifier NOT NULL,
            CONSTRAINT FK_SupplierReturns_PurchaseReceipts_PurchaseReceiptId
                FOREIGN KEY (PurchaseReceiptId)
                REFERENCES procurement.PurchaseReceipts (PurchaseReceiptId)
                ON DELETE NO ACTION
        );
        """;
}
