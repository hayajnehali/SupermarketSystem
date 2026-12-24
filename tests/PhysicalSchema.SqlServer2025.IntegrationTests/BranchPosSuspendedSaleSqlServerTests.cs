using Branch.Domain.Pos.Shifts;
using Branch.Domain.Pos.Sales;
using Branch.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود سلة البيع المعلّقة وبنودها المعتمدة في TD-20 §4 وTD-32G.
/// </summary>
public sealed class BranchPosSuspendedSaleSqlServerTests
{
    private static readonly Dictionary<string, (string Type, bool Nullable)> ApprovedColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        // sales.SuspendedSales
        ["SuspendedSaleId"] = ("uniqueidentifier", false),
        ["CashierShiftId"] = ("uniqueidentifier", false),
        ["CashierEmployeeId"] = ("uniqueidentifier", false),
        ["POSDeviceId"] = ("uniqueidentifier", false),
        ["SuspendedStatus"] = ("tinyint", false),
        ["CreatedAtUtc"] = ("datetime2", false),
        ["SuspendedAtUtc"] = ("datetime2", false),
        ["ResumedAtUtc"] = ("datetime2", true),
        ["RowVersion"] = ("timestamp", false),
        // sales.SuspendedSaleLines
        ["SuspendedSaleLineId"] = ("uniqueidentifier", false),
        ["SuspendedSaleId"] = ("uniqueidentifier", false),
        ["ProductId"] = ("uniqueidentifier", false),
        ["ProductUnitId"] = ("uniqueidentifier", false),
        ["Quantity"] = ("decimal", false),
        ["LastDisplayedUnitPrice"] = ("decimal", true),
        ["AddedAtUtc"] = ("datetime2", false)
    };

    [Fact]
    public async Task Approved_Columns_Keys_Checks_And_Foreign_Keys_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPosSuspendedContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 21, 11, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        Assert.Equal("PK_SuspendedSales", await ReadPrimaryKeyNameAsync(database, "sales.SuspendedSales"));
        Assert.Equal("PK_SuspendedSaleLines", await ReadPrimaryKeyNameAsync(database, "sales.SuspendedSaleLines"));

        var shiftColumns = await ReadColumnsAsync(database, "sales.SuspendedSales");
        Assert.Equal(9, shiftColumns.Count);
        AssertApprovedColumns("sales.SuspendedSales", shiftColumns);

        var lineColumns = await ReadColumnsAsync(database, "sales.SuspendedSaleLines");
        Assert.Equal(7, lineColumns.Count);
        AssertApprovedColumns("sales.SuspendedSaleLines", lineColumns);

        var checks = await database.QueryAsync(
            "SELECT name AS Name FROM sys.check_constraints WHERE parent_object_id IN " +
            "(OBJECT_ID('sales.SuspendedSales'), OBJECT_ID('sales.SuspendedSaleLines'))");
        var checkName = Assert.Single(checks);
        Assert.Equal("CK_SuspendedSales_SuspendedStatus_Code", (string)checkName["Name"]!);

        var foreignKeys = await database.QueryAsync(
            "SELECT fk.name AS Name, fk.delete_referential_action_desc AS [Action] FROM sys.foreign_keys AS fk " +
            "WHERE fk.parent_object_id IN (OBJECT_ID('sales.SuspendedSales'), OBJECT_ID('sales.SuspendedSaleLines'))");
        Assert.Equal(2, foreignKeys.Count);
        Assert.All(foreignKeys, foreignKey => Assert.Equal("NO_ACTION", (string)foreignKey["Action"]!));
        Assert.Contains(foreignKeys, foreignKey => (string)foreignKey["Name"]! == "FK_SuspendedSales_CashierShifts_CashierShiftId");
        Assert.Contains(foreignKeys, foreignKey => (string)foreignKey["Name"]! == "FK_SuspendedSaleLines_SuspendedSales_SuspendedSaleId");

        foreach (var table in new[] { "sales.SuspendedSales", "sales.SuspendedSaleLines" })
        {
            var uniqueIndexes = await database.QueryAsync(
                $"SELECT name AS Name FROM sys.indexes WHERE object_id = OBJECT_ID('{table}') " +
                "AND is_unique = 1 AND index_id <> 1");
            Assert.Empty(uniqueIndexes);
        }
    }

    [Fact]
    public async Task Suspended_Sale_Should_Roundtrip_Resume_And_Enforce_Status_And_Local_Foreign_Keys()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPosSuspendedModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 21, 11, 30, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var cashierEmployeeId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var createdAt = clock.UtcNow.UtcDateTime;
        var suspendedAt = createdAt.AddMinutes(2);
        var shift = CashierShift.Open(
            cashierEmployeeId,
            deviceId,
            createdAt,
            openingCashAmount: 100m,
            createdOperationId: Guid.NewGuid());
        context.Set<CashierShift>().Add(shift);
        await context.SaveChangesAsync();

        var suspendedSale = SuspendedSale.Create(shift.Id, cashierEmployeeId, deviceId, createdAt, suspendedAt);
        var productId = Guid.NewGuid();
        var unitId = Guid.NewGuid();
        suspendedSale.AddLine(productId, unitId, quantity: 2.5m, suspendedAt.AddMinutes(1), lastDisplayedUnitPrice: 1.25m);
        context.Set<SuspendedSale>().Add(suspendedSale);
        await context.SaveChangesAsync();

        var createdVersion = await ReadRowVersionAsync(database, suspendedSale.Id);
        var resumedAt = suspendedAt.AddMinutes(5);
        suspendedSale.Resume(resumedAt);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var stored = await context.Set<SuspendedSale>()
            .Include(x => x.Lines)
            .SingleAsync(x => x.Id == suspendedSale.Id);
        Assert.Equal(SuspendedSaleStatus.Resumed, stored.Status);
        Assert.Equal(createdAt, stored.CreatedAtUtc);
        Assert.Equal(suspendedAt, stored.SuspendedAtUtc);
        Assert.Equal(resumedAt, stored.ResumedAtUtc);
        Assert.Equal(shift.Id, stored.CashierShiftId);
        var line = Assert.Single(stored.Lines);
        Assert.Equal(productId, line.ProductId);
        Assert.Equal(unitId, line.ProductUnitId);
        Assert.Equal(2.5m, line.Quantity);
        Assert.Equal(1.25m, line.LastDisplayedUnitPrice);
        Assert.Equal(suspendedAt.AddMinutes(1), line.AddedAtUtc);
        Assert.NotEqual(createdVersion, await ReadRowVersionAsync(database, stored.Id));

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.SuspendedSales SET SuspendedStatus = 9 WHERE SuspendedSaleId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM sales.CashierShifts WHERE CashierShiftId = '{shift.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM sales.SuspendedSales WHERE SuspendedSaleId = '{stored.Id}'"));
    }

    private static async Task<string> ReadPrimaryKeyNameAsync(SqlServer2025TestDatabase database, string table)
    {
        var rows = await database.QueryAsync(
            "SELECT kc.name AS Name FROM sys.key_constraints AS kc " +
            $"WHERE kc.parent_object_id = OBJECT_ID('{table}') AND kc.type = 'PK'");
        return (string)Assert.Single(rows)["Name"]!;
    }

    private static Task<IReadOnlyList<Dictionary<string, object?>>> ReadColumnsAsync(
        SqlServer2025TestDatabase database,
        string table) =>
        database.QueryAsync(
            "SELECT c.name AS Name, t.name AS TypeName, c.is_nullable AS IsNullable " +
            "FROM sys.columns AS c JOIN sys.types AS t ON t.user_type_id = c.user_type_id " +
            $"WHERE c.object_id = OBJECT_ID('{table}')");

    private static void AssertApprovedColumns(string table, IReadOnlyList<Dictionary<string, object?>> columns)
    {
        foreach (var column in columns)
        {
            var name = (string)column["Name"]!;
            Assert.True(
                ApprovedColumns.TryGetValue(name, out var approved),
                $"Unexpected column {table}.{name}");
            Assert.Equal(approved.Type, (string)column["TypeName"]!);
            Assert.Equal(approved.Nullable, (bool)column["IsNullable"]!);
        }
    }

    private static BranchDbContext CreateContext(SqlServer2025TestDatabase database, FixedClock clock) =>
        new(new DbContextOptionsBuilder<BranchDbContext>()
            .UseSqlServer(database.ConnectionString)
            .Options, clock);

    private static async Task<byte[]> ReadRowVersionAsync(SqlServer2025TestDatabase database, Guid suspendedSaleId)
    {
        var row = Assert.Single(await database.QueryAsync(
            "SELECT RowVersion AS RowVersion FROM sales.SuspendedSales " +
            $"WHERE SuspendedSaleId = '{suspendedSaleId}'"));
        return (byte[])row["RowVersion"]!;
    }

    private static async Task AssertSqlErrorAsync(int expectedNumber, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            var sqlException = FindSqlException(exception);
            Assert.True(
                sqlException is not null,
                $"Expected SQL Server error {expectedNumber}, got {exception.GetType().Name}: {exception.Message}");
            Assert.Equal(expectedNumber, sqlException!.Number);
            return;
        }

        throw new InvalidOperationException($"Expected SQL Server error {expectedNumber}, but no exception was thrown.");
    }

    private static SqlException? FindSqlException(Exception exception) =>
        exception switch
        {
            SqlException sqlException => sqlException,
            { InnerException: { } innerException } => FindSqlException(innerException),
            _ => null
        };

    /// <summary>
    /// يوفّر لحظة UTC ثابتة لبناء دورة حياة السلة المعلّقة المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
