using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لعقد ProposedAdditionalInfo في ProductRequestLines (F-42-03).
/// تثبت قيود JSON OBJECT والحجم بالبايت فقط؛ تحقق schemaVersion والحقول المسموحة يبقى في Application Layer.
/// </summary>
public sealed class ProductRequestPayloadContractTests
{
    [Fact]
    public async Task Proposed_Additional_Info_Must_Be_An_Optional_Json_Object_Within_16384_Bytes()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("ProductRequestPayload");
        Assert.StartsWith("17.", database.ProductVersion);

        await database.ExecuteAsync("CREATE SCHEMA catalog;");
        await database.ExecuteAsync("""
            CREATE TABLE catalog.ProductRequestLines
            (
                ProductRequestLineId uniqueidentifier NOT NULL
                    CONSTRAINT PK_ProductRequestLines PRIMARY KEY,
                ProposedAdditionalInfo nvarchar(max) NULL,
                CONSTRAINT CK_ProductRequestLines_ProposedAdditionalInfo_Json
                    CHECK (ProposedAdditionalInfo IS NULL OR ISJSON(ProposedAdditionalInfo, OBJECT) = 1),
                CONSTRAINT CK_ProductRequestLines_ProposedAdditionalInfo_Size
                    CHECK (ProposedAdditionalInfo IS NULL OR DATALENGTH(ProposedAdditionalInfo) <= 16384)
            );
            """);

        // NULL is allowed; a version-1 object is accepted. Build an exact 16,384-byte JSON
        // value so the boundary is proven rather than approximated.
        await database.ExecuteAsync("""
            DECLARE @Prefix nvarchar(max) = N'{"schemaVersion":1,"proposal":{"padding":"';
            DECLARE @Suffix nvarchar(max) = N'"}}';
            DECLARE @PaddingLength int = 8192 - LEN(@Prefix) - LEN(@Suffix);
            DECLARE @AtLimit nvarchar(max) = @Prefix + REPLICATE(CONVERT(nvarchar(max), N'a'), @PaddingLength) + @Suffix;

            IF DATALENGTH(@AtLimit) <> 16384
                THROW 51000, 'The positive payload fixture is not exactly 16384 bytes.', 1;

            INSERT INTO catalog.ProductRequestLines (ProductRequestLineId, ProposedAdditionalInfo)
            VALUES
                ('a4200000-0000-0000-0000-000000000001', NULL),
                ('a4200000-0000-0000-0000-000000000002', N'{"schemaVersion":1,"proposal":{"name":"Sample"}}'),
                ('a4200000-0000-0000-0000-000000000003', @AtLimit);
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO catalog.ProductRequestLines (ProductRequestLineId, ProposedAdditionalInfo)
            VALUES ('a4200000-0000-0000-0000-000000000004', N'{malformed}');
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO catalog.ProductRequestLines (ProductRequestLineId, ProposedAdditionalInfo)
            VALUES ('a4200000-0000-0000-0000-000000000005', N'["array-not-object"]');
            """);

        await AssertCheckViolationAsync(database, """
            DECLARE @Prefix nvarchar(max) = N'{"schemaVersion":1,"proposal":{"padding":"';
            DECLARE @Suffix nvarchar(max) = N'"}}';
            DECLARE @PaddingLength int = 8193 - LEN(@Prefix) - LEN(@Suffix);
            DECLARE @OverLimit nvarchar(max) = @Prefix + REPLICATE(CONVERT(nvarchar(max), N'a'), @PaddingLength) + @Suffix;

            IF DATALENGTH(@OverLimit) <> 16386
                THROW 51001, 'The negative payload fixture is not 16386 bytes.', 1;

            INSERT INTO catalog.ProductRequestLines (ProductRequestLineId, ProposedAdditionalInfo)
            VALUES ('a4200000-0000-0000-0000-000000000006', @OverLimit);
            """);

        var constraints = await database.QueryAsync("""
            SELECT cc.name, cc.is_disabled, cc.is_not_trusted
            FROM sys.check_constraints AS cc
            INNER JOIN sys.tables AS t ON t.object_id = cc.parent_object_id
            INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
            WHERE s.name = N'catalog' AND t.name = N'ProductRequestLines'
            ORDER BY cc.name;
            """);

        Assert.Equal(
            new[]
            {
                "CK_ProductRequestLines_ProposedAdditionalInfo_Json",
                "CK_ProductRequestLines_ProposedAdditionalInfo_Size"
            },
            constraints.Select(row => (string)row["name"]!).ToArray());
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
}
