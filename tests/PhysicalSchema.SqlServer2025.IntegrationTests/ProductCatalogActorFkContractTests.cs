using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لعقود F-42-01: تسعة مفاتيح هوية محلية في Central،
/// مقابل حفظ GUID الممثل كقيمة correlation بلا FK في Branch projection.
/// </summary>
public sealed class ProductCatalogActorFkContractTests
{
    private static readonly Guid UserId = Guid.Parse("a4200000-0000-0000-0000-000000000001");
    private static readonly Guid UnknownUserId = Guid.Parse("a4200000-0000-0000-0000-000000000099");

    [Fact]
    public async Task Central_catalog_actor_fields_reference_auth_users_with_enabled_trusted_no_action_fks()
    {
        await using var central = await CreateCentralAsync();
        await central.ExecuteAsync($"""
            INSERT auth.Users(UserId) VALUES ('{UserId}');
            INSERT catalog.ProductCategories(ProductCategoryId,CreatedByUserId,UpdatedByUserId)
            VALUES ('a4210000-0000-0000-0000-000000000001','{UserId}','{UserId}');
            INSERT catalog.Products(ProductId,CreatedByUserId,UpdatedByUserId,DeactivatedByUserId)
            VALUES ('a4220000-0000-0000-0000-000000000001','{UserId}','{UserId}','{UserId}');
            INSERT catalog.ProductBranchAvailability(ProductBranchAvailabilityId,UpdatedByUserId)
            VALUES ('a4230000-0000-0000-0000-000000000001','{UserId}');
            INSERT catalog.ProductBarcodes(ProductBarcodeId,CreatedByUserId)
            VALUES ('a4240000-0000-0000-0000-000000000001','{UserId}');
            INSERT catalog.ProductMedia(ProductMediaId,CreatedByUserId)
            VALUES ('a4250000-0000-0000-0000-000000000001','{UserId}');
            INSERT catalog.ProductRequestDecisions(ProductRequestDecisionId,DecidedByUserId)
            VALUES ('a4260000-0000-0000-0000-000000000001','{UserId}');
            """);

        var rows = await central.QueryAsync("""
            SELECT fk.name AS ForeignKeyName, parent.name AS TableName,
                   parentColumn.name AS ColumnName, referenced.name AS PrincipalTable,
                   referencedColumn.name AS PrincipalColumn,
                   fk.delete_referential_action AS DeleteAction,
                   fk.is_disabled AS IsDisabled, fk.is_not_trusted AS IsNotTrusted
            FROM sys.foreign_keys fk
            JOIN sys.tables parent ON parent.object_id=fk.parent_object_id
            JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id=fk.object_id
            JOIN sys.columns parentColumn ON parentColumn.object_id=fkc.parent_object_id AND parentColumn.column_id=fkc.parent_column_id
            JOIN sys.tables referenced ON referenced.object_id=fk.referenced_object_id
            JOIN sys.columns referencedColumn ON referencedColumn.object_id=fkc.referenced_object_id AND referencedColumn.column_id=fkc.referenced_column_id
            WHERE fk.name LIKE 'FK_F42_Actor_%'
            ORDER BY parent.name,parentColumn.name;
            """);

        var expected = new[]
        {
            ("ProductCategories","CreatedByUserId"),
            ("ProductCategories","UpdatedByUserId"),
            ("Products","CreatedByUserId"),
            ("Products","UpdatedByUserId"),
            ("Products","DeactivatedByUserId"),
            ("ProductBranchAvailability","UpdatedByUserId"),
            ("ProductBarcodes","CreatedByUserId"),
            ("ProductMedia","CreatedByUserId"),
            ("ProductRequestDecisions","DecidedByUserId")
        }.OrderBy(x=>x.Item1,StringComparer.Ordinal).ThenBy(x=>x.Item2,StringComparer.Ordinal).ToArray();

        Assert.Equal(9, rows.Count);
        Assert.Equal(expected, rows.Select(x=>((string)x["TableName"]!, (string)x["ColumnName"]!)).ToArray());
        Assert.All(rows, row =>
        {
            Assert.Equal("Users", row["PrincipalTable"]);
            Assert.Equal("UserId", row["PrincipalColumn"]);
            Assert.Equal((byte)0, Convert.ToByte(row["DeleteAction"]));
            Assert.False(Convert.ToBoolean(row["IsDisabled"]));
            Assert.False(Convert.ToBoolean(row["IsNotTrusted"]));
        });

        await AssertSqlViolationAsync(central, $"""
            INSERT catalog.ProductCategories(ProductCategoryId,CreatedByUserId)
            VALUES ('a4210000-0000-0000-0000-000000000099','{UnknownUserId}');
            """);
        await AssertSqlViolationAsync(central, $"DELETE auth.Users WHERE UserId='{UserId}';");
    }

    [Fact]
    public async Task Branch_read_only_catalogue_actor_guids_remain_correlations_without_identity_fks()
    {
        await using var branch = await CreateBranchAsync();
        await branch.ExecuteAsync($"""
            INSERT catalog.ProductCategories(ProductCategoryId,CreatedByUserId,UpdatedByUserId)
            VALUES ('a4310000-0000-0000-0000-000000000001','{UnknownUserId}','{UnknownUserId}');
            INSERT catalog.Products(ProductId,CreatedByUserId,UpdatedByUserId,DeactivatedByUserId)
            VALUES ('a4320000-0000-0000-0000-000000000001','{UnknownUserId}','{UnknownUserId}','{UnknownUserId}');
            INSERT catalog.ProductBranchAvailability(ProductBranchAvailabilityId,UpdatedByUserId)
            VALUES ('a4330000-0000-0000-0000-000000000001','{UnknownUserId}');
            INSERT catalog.ProductBarcodes(ProductBarcodeId,CreatedByUserId)
            VALUES ('a4340000-0000-0000-0000-000000000001','{UnknownUserId}');
            INSERT catalog.ProductMedia(ProductMediaId,CreatedByUserId)
            VALUES ('a4350000-0000-0000-0000-000000000001','{UnknownUserId}');
            """);

        var rows = await branch.QueryAsync("""
            SELECT COUNT(*) AS ActorForeignKeyCount
            FROM sys.foreign_key_columns fkc
            JOIN sys.columns c ON c.object_id=fkc.parent_object_id AND c.column_id=fkc.parent_column_id
            WHERE c.name IN ('CreatedByUserId','UpdatedByUserId','DeactivatedByUserId','DecidedByUserId');
            """);
        Assert.Equal(0, Convert.ToInt32(Assert.Single(rows)["ActorForeignKeyCount"]));
    }

    private static async Task<SqlServer2025TestDatabase> CreateCentralAsync()
    {
        var db = await SqlServer2025TestDatabase.CreateAsync("CentralF42ActorFks");
        Assert.StartsWith("17.", db.ProductVersion);
        await db.ExecuteAsync("CREATE SCHEMA auth;");
        await db.ExecuteAsync("CREATE SCHEMA catalog;");
        await db.ExecuteAsync(CentralSchema);
        return db;
    }

    private static async Task<SqlServer2025TestDatabase> CreateBranchAsync()
    {
        var db = await SqlServer2025TestDatabase.CreateAsync("BranchF42ActorCorrelations");
        Assert.StartsWith("17.", db.ProductVersion);
        await db.ExecuteAsync("CREATE SCHEMA catalog;");
        await db.ExecuteAsync(BranchSchema);
        return db;
    }

    private static async Task AssertSqlViolationAsync(SqlServer2025TestDatabase db, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => db.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private const string CentralSchema = """
        CREATE TABLE auth.Users(UserId uniqueidentifier NOT NULL PRIMARY KEY);
        CREATE TABLE catalog.ProductCategories(
          ProductCategoryId uniqueidentifier NOT NULL PRIMARY KEY,
          CreatedByUserId uniqueidentifier NULL, UpdatedByUserId uniqueidentifier NULL,
          CONSTRAINT FK_F42_Actor_ProductCategories_CreatedBy FOREIGN KEY(CreatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION,
          CONSTRAINT FK_F42_Actor_ProductCategories_UpdatedBy FOREIGN KEY(UpdatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE catalog.Products(
          ProductId uniqueidentifier NOT NULL PRIMARY KEY,
          CreatedByUserId uniqueidentifier NULL, UpdatedByUserId uniqueidentifier NULL, DeactivatedByUserId uniqueidentifier NULL,
          CONSTRAINT FK_F42_Actor_Products_CreatedBy FOREIGN KEY(CreatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION,
          CONSTRAINT FK_F42_Actor_Products_UpdatedBy FOREIGN KEY(UpdatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION,
          CONSTRAINT FK_F42_Actor_Products_DeactivatedBy FOREIGN KEY(DeactivatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE catalog.ProductBranchAvailability(
          ProductBranchAvailabilityId uniqueidentifier NOT NULL PRIMARY KEY, UpdatedByUserId uniqueidentifier NULL,
          CONSTRAINT FK_F42_Actor_ProductBranchAvailability_UpdatedBy FOREIGN KEY(UpdatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE catalog.ProductBarcodes(
          ProductBarcodeId uniqueidentifier NOT NULL PRIMARY KEY, CreatedByUserId uniqueidentifier NULL,
          CONSTRAINT FK_F42_Actor_ProductBarcodes_CreatedBy FOREIGN KEY(CreatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE catalog.ProductMedia(
          ProductMediaId uniqueidentifier NOT NULL PRIMARY KEY, CreatedByUserId uniqueidentifier NULL,
          CONSTRAINT FK_F42_Actor_ProductMedia_CreatedBy FOREIGN KEY(CreatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE catalog.ProductRequestDecisions(
          ProductRequestDecisionId uniqueidentifier NOT NULL PRIMARY KEY, DecidedByUserId uniqueidentifier NOT NULL,
          CONSTRAINT FK_F42_Actor_ProductRequestDecisions_DecidedBy FOREIGN KEY(DecidedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        """;

    private const string BranchSchema = """
        CREATE TABLE catalog.ProductCategories(
          ProductCategoryId uniqueidentifier NOT NULL PRIMARY KEY,
          CreatedByUserId uniqueidentifier NULL, UpdatedByUserId uniqueidentifier NULL);
        CREATE TABLE catalog.Products(
          ProductId uniqueidentifier NOT NULL PRIMARY KEY,
          CreatedByUserId uniqueidentifier NULL, UpdatedByUserId uniqueidentifier NULL, DeactivatedByUserId uniqueidentifier NULL);
        CREATE TABLE catalog.ProductBranchAvailability(
          ProductBranchAvailabilityId uniqueidentifier NOT NULL PRIMARY KEY, UpdatedByUserId uniqueidentifier NULL);
        CREATE TABLE catalog.ProductBarcodes(
          ProductBarcodeId uniqueidentifier NOT NULL PRIMARY KEY, CreatedByUserId uniqueidentifier NULL);
        CREATE TABLE catalog.ProductMedia(
          ProductMediaId uniqueidentifier NOT NULL PRIMARY KEY, CreatedByUserId uniqueidentifier NULL);
        """;
}
