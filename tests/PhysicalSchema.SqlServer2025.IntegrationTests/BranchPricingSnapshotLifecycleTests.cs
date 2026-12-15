using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات F-45-02 لدورة نشر BranchPricingSnapshots: bootstrap والاستبدال الذري والتزامن والتراجع.
/// تستخدم قفل صف لكل Branch في عقد الاختبار لإثبات التسلسل المطلوب دون ادعاء وجود نشر إنتاجي.
/// </summary>
public sealed class BranchPricingSnapshotLifecycleTests
{
    [Fact]
    public async Task Bootstrap_Atomic_Replacement_Concurrent_Activation_And_Rollback_Preserve_Exactly_One_Active_Snapshot()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPricingSnapshotLifecycle");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA pricing;");
        await database.ExecuteAsync("""
            CREATE TABLE pricing.BranchPublicationLocks
            (
                BranchId uniqueidentifier NOT NULL CONSTRAINT PK_BranchPublicationLocks PRIMARY KEY
            );
            CREATE TABLE pricing.BranchPricingSnapshots
            (
                BranchPricingSnapshotId uniqueidentifier NOT NULL CONSTRAINT PK_BranchPricingSnapshots PRIMARY KEY,
                -- Test-harness partition only; the production per-Branch database has no BranchId column.
                -- Test-harness partition only; the production per-Branch database has no BranchId column.
                BranchId uniqueidentifier NOT NULL,
                PriceVersionNumber bigint NOT NULL,
                PromotionVersionNumber bigint NOT NULL,
                AppliedAtUtc datetime2(3) NOT NULL,
                PayloadHash binary(32) NOT NULL,
                IsActive bit NOT NULL,
                RowVersion rowversion NOT NULL,
                CONSTRAINT CK_BranchPricingSnapshots_VersionNumbers_Positive
                    CHECK (PriceVersionNumber > 0 AND PromotionVersionNumber > 0)
            );
            CREATE UNIQUE INDEX UX_BranchPricingSnapshots_OneActivePerBranch
                ON pricing.BranchPricingSnapshots(BranchId)
                WHERE IsActive = 1;
            """);
        await database.ExecuteAsync(ActivationProcedureSql);

        var branchId = Guid.Parse("45000000-0000-0000-0000-000000000001");
        var first = Guid.Parse("45000000-0000-0000-0000-000000000011");
        var second = Guid.Parse("45000000-0000-0000-0000-000000000012");
        var third = Guid.Parse("45000000-0000-0000-0000-000000000013");

        await database.ExecuteAsync($"""
            INSERT INTO pricing.BranchPublicationLocks VALUES ('{branchId}');
            INSERT INTO pricing.BranchPricingSnapshots
                (BranchPricingSnapshotId, BranchId, PriceVersionNumber, PromotionVersionNumber, AppliedAtUtc, PayloadHash, IsActive)
            VALUES
                ('{first}', '{branchId}', 1, 1, SYSUTCDATETIME(), HASHBYTES('SHA2_256', 'A'), 0),
                ('{second}', '{branchId}', 2, 2, SYSUTCDATETIME(), HASHBYTES('SHA2_256', 'B'), 0),
                ('{third}', '{branchId}', 3, 3, SYSUTCDATETIME(), HASHBYTES('SHA2_256', 'C'), 0);
            """);

        Assert.Equal(0, await ActiveCountAsync(database, branchId)); // Bootstrap is the only permitted zero-active state.
        await database.ExecuteAsync($"EXEC pricing.ActivateBranchPricingSnapshot '{branchId}', '{first}', 0;");
        Assert.Equal(first, await ActiveSnapshotAsync(database, branchId));

        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() =>
            database.ExecuteAsync($"EXEC pricing.ActivateBranchPricingSnapshot '{branchId}', '{second}', 1;"));
        Assert.Equal(first, await ActiveSnapshotAsync(database, branchId)); // failed replacement preserves previous active snapshot

        await Task.WhenAll(
            database.ExecuteAsync($"EXEC pricing.ActivateBranchPricingSnapshot '{branchId}', '{second}', 0;"),
            database.ExecuteAsync($"EXEC pricing.ActivateBranchPricingSnapshot '{branchId}', '{third}', 0;"));

        Assert.Equal(1, await ActiveCountAsync(database, branchId));
        var activeId = await ActiveSnapshotAsync(database, branchId);
        Assert.Contains(activeId, new[] { second, third });

        var index = await database.QueryAsync("""
            SELECT i.name, i.is_unique, i.has_filter, i.filter_definition
            FROM sys.indexes AS i
            WHERE i.object_id = OBJECT_ID(N'pricing.BranchPricingSnapshots')
              AND i.name = N'UX_BranchPricingSnapshots_OneActivePerBranch';
            """);
        var uniqueIndex = Assert.Single(index);
        Assert.Equal(true, uniqueIndex["is_unique"]);
        Assert.Equal(true, uniqueIndex["has_filter"]);
        Assert.Contains("IsActive", uniqueIndex["filter_definition"]?.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("1", uniqueIndex["filter_definition"]?.ToString(), StringComparison.OrdinalIgnoreCase);

        var columns = await database.QueryAsync("""
            SELECT c.name, t.name AS type_name, c.max_length, c.precision, c.scale, c.is_nullable, c.system_type_id
            FROM sys.columns AS c
            INNER JOIN sys.types AS t ON c.user_type_id = t.user_type_id
            WHERE c.object_id = OBJECT_ID(N'pricing.BranchPricingSnapshots');
            """);
        var priceVersion = Assert.Single(columns.Where(c => Equals(c["name"], "PriceVersionNumber")));
        Assert.Equal("bigint", priceVersion["type_name"]?.ToString());
        Assert.Equal((short)8, Convert.ToInt16(priceVersion["max_length"], System.Globalization.CultureInfo.InvariantCulture));
        var promotionVersion = Assert.Single(columns.Where(c => Equals(c["name"], "PromotionVersionNumber")));
        Assert.Equal("bigint", promotionVersion["type_name"]?.ToString());
        var appliedAt = Assert.Single(columns.Where(c => Equals(c["name"], "AppliedAtUtc")));
        Assert.Equal("datetime2", appliedAt["type_name"]?.ToString());
        Assert.Equal((byte)3, Convert.ToByte(appliedAt["scale"], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(false, appliedAt["is_nullable"]);
        var payloadHash = Assert.Single(columns.Where(c => Equals(c["name"], "PayloadHash")));
        Assert.Equal("binary", payloadHash["type_name"]?.ToString());
        Assert.Equal((short)32, Convert.ToInt16(payloadHash["max_length"], System.Globalization.CultureInfo.InvariantCulture));
        var rowVersion = Assert.Single(columns.Where(c => Equals(c["name"], "RowVersion")));
        Assert.Equal((byte)189, Convert.ToByte(rowVersion["system_type_id"], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal((short)8, Convert.ToInt16(rowVersion["max_length"], System.Globalization.CultureInfo.InvariantCulture));
    }

    private static async Task<int> ActiveCountAsync(SqlServer2025TestDatabase database, Guid branchId)
    {
        var rows = await database.QueryAsync($"SELECT COUNT(*) AS ActiveCount FROM pricing.BranchPricingSnapshots WHERE BranchId = '{branchId}' AND IsActive = 1;");
        return Convert.ToInt32(Assert.Single(rows)["ActiveCount"], System.Globalization.CultureInfo.InvariantCulture);
    }

    private static async Task<Guid> ActiveSnapshotAsync(SqlServer2025TestDatabase database, Guid branchId)
    {
        var rows = await database.QueryAsync($"SELECT BranchPricingSnapshotId FROM pricing.BranchPricingSnapshots WHERE BranchId = '{branchId}' AND IsActive = 1;");
        return Guid.Parse(Assert.IsType<Guid>(Assert.Single(rows)["BranchPricingSnapshotId"]).ToString());
    }

    private const string ActivationProcedureSql = """
        CREATE OR ALTER PROCEDURE pricing.ActivateBranchPricingSnapshot
            @BranchId uniqueidentifier,
            @SnapshotId uniqueidentifier,
            @FailAfterDeactivation bit
        AS
        BEGIN
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            BEGIN TRY
                BEGIN TRANSACTION;
                IF NOT EXISTS
                (
                    SELECT 1
                    FROM pricing.BranchPublicationLocks WITH (UPDLOCK, HOLDLOCK)
                    WHERE BranchId = @BranchId
                )
                    THROW 51000, 'Branch publication lock row is missing.', 1;

                IF NOT EXISTS
                (
                    SELECT 1 FROM pricing.BranchPricingSnapshots
                    WHERE BranchPricingSnapshotId = @SnapshotId AND BranchId = @BranchId
                )
                    THROW 51001, 'Snapshot does not belong to Branch.', 1;

                UPDATE pricing.BranchPricingSnapshots
                SET IsActive = 0
                WHERE BranchId = @BranchId AND IsActive = 1;

                IF @FailAfterDeactivation = 1
                    THROW 51002, 'Injected failure after deactivation.', 1;

                UPDATE pricing.BranchPricingSnapshots
                SET IsActive = 1, AppliedAtUtc = SYSUTCDATETIME()
                WHERE BranchPricingSnapshotId = @SnapshotId AND BranchId = @BranchId;

                IF @@ROWCOUNT <> 1
                    THROW 51003, 'Snapshot activation failed.', 1;

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH
        END;
        """;
}
