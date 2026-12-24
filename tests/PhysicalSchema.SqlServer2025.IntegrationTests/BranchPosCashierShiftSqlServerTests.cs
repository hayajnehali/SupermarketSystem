using Branch.Domain.Pos.Shifts;
using Branch.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود وردية الكاشير ودرج النقد والتسوية المعتمدة في TD-20 §3 وTD-32G.
/// </summary>
public sealed class BranchPosCashierShiftSqlServerTests
{
    private static readonly Dictionary<string, (string Type, bool Nullable)> ApprovedColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        // sales.CashierShifts
        ["CashierShiftId"] = ("uniqueidentifier", false),
        ["CashierEmployeeId"] = ("uniqueidentifier", false),
        ["POSDeviceId"] = ("uniqueidentifier", false),
        ["ShiftStatus"] = ("tinyint", false),
        ["OpenedAtUtc"] = ("datetime2", false),
        ["OpeningCashAmount"] = ("decimal", false),
        ["ClosedAtUtc"] = ("datetime2", true),
        ["ClosedByEmployeeId"] = ("uniqueidentifier", true),
        ["CreatedOperationId"] = ("uniqueidentifier", false),
        ["RowVersion"] = ("timestamp", false),
        // sales.CashDrawerTransactions
        ["CashDrawerTransactionId"] = ("uniqueidentifier", false),
        ["CashierShiftId"] = ("uniqueidentifier", false),
        ["TransactionType"] = ("tinyint", false),
        ["Amount"] = ("decimal", false),
        ["SourceTransactionType"] = ("nvarchar", true),
        ["SourceTransactionId"] = ("uniqueidentifier", true),
        ["RecordedByEmployeeId"] = ("uniqueidentifier", false),
        ["RecordedAtUtc"] = ("datetime2", false),
        ["Reason"] = ("nvarchar", true),
        ["OperationId"] = ("uniqueidentifier", false),
        // sales.CashDrawerReconciliations
        ["CashDrawerReconciliationId"] = ("uniqueidentifier", false),
        ["ExpectedCashAmount"] = ("decimal", false),
        ["CountedCashAmount"] = ("decimal", false),
        ["DifferenceAmount"] = ("decimal", false),
        ["DifferenceReason"] = ("nvarchar", true),
        ["ReconciledByEmployeeId"] = ("uniqueidentifier", false),
        ["ReconciledAtUtc"] = ("datetime2", false)
    };

    private static readonly string[] ApprovedTables =
    [
        "sales.CashierShifts",
        "sales.CashDrawerTransactions",
        "sales.CashDrawerReconciliations"
    ];

    [Fact]
    public async Task Approved_Columns_Keys_Checks_And_Indexes_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPosShiftContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 21, 8, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var expectedByTable = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["sales.CashierShifts"] = "PK_CashierShifts",
            ["sales.CashDrawerTransactions"] = "PK_CashDrawerTransactions",
            ["sales.CashDrawerReconciliations"] = "PK_CashDrawerReconciliations"
        };
        foreach (var table in ApprovedTables)
        {
            var tableName = table[(table.IndexOf('.') + 1)..];
            Assert.Equal(
                expectedByTable[table],
                (string)Assert.Single(await database.QueryAsync(
                    "SELECT kc.name AS Name FROM sys.key_constraints AS kc " +
                    $"WHERE kc.parent_object_id = OBJECT_ID('{table}') AND kc.type = 'PK'"))["Name"]!);

            var columns = await database.QueryAsync(
                "SELECT c.name AS Name, t.name AS TypeName, c.is_nullable AS IsNullable " +
                "FROM sys.columns AS c JOIN sys.types AS t ON t.user_type_id = c.user_type_id " +
                $"WHERE c.object_id = OBJECT_ID('{table}')");
            Assert.Equal(ApprovedColumns.Keys.Count(key => IsColumnOf(key, tableName)), columns.Count);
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

        var checkNames = await database.QueryAsync(
            "SELECT name AS Name FROM sys.check_constraints WHERE parent_object_id IN (" +
            "OBJECT_ID('sales.CashierShifts'), OBJECT_ID('sales.CashDrawerTransactions'), " +
            "OBJECT_ID('sales.CashDrawerReconciliations'))");
        var approvedChecks = new[] { "CK_CashierShifts_ShiftStatus_Code", "CK_CashDrawerTransactions_TransactionType_Code" };
        Assert.Equal(approvedChecks.Length, checkNames.Count);
        Assert.All(checkNames, row => Assert.Contains((string)row["Name"]!, approvedChecks));

        var foreignKeys = await database.QueryAsync(
            "SELECT fk.name AS Name, OBJECT_SCHEMA_NAME(fk.parent_object_id) + '.' + OBJECT_NAME(fk.parent_object_id) AS [Table], " +
            "fk.delete_referential_action_desc AS [Action] FROM sys.foreign_keys AS fk " +
            "WHERE fk.parent_object_id IN (OBJECT_ID('sales.CashDrawerTransactions'), OBJECT_ID('sales.CashDrawerReconciliations'))");
        Assert.Equal(2, foreignKeys.Count);
        Assert.All(foreignKeys, foreignKey => Assert.Equal("NO_ACTION", foreignKey["Action"]));
        Assert.Contains(foreignKeys, foreignKey => (string)foreignKey["Name"]! == "FK_CashDrawerTransactions_CashierShifts_CashierShiftId");
        Assert.Contains(foreignKeys, foreignKey => (string)foreignKey["Name"]! == "FK_CashDrawerReconciliations_CashierShifts_CashierShiftId");

        var indexes = await database.QueryAsync(
            "SELECT i.name AS Name, i.is_unique AS IsUnique, i.filter_definition AS Filter, " +
            "(SELECT STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal) " +
            " FROM sys.index_columns AS ic JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id " +
            " WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0) AS [Columns] " +
            "FROM sys.indexes AS i WHERE i.object_id = OBJECT_ID('sales.CashierShifts') AND i.index_id > 1");
        Assert.Equal(3, indexes.Count);
        AssertIndex(indexes, "UX_CashierShifts_CashierEmployeeId", isUnique: true, "([ShiftStatus]=(1))", "CashierEmployeeId");
        AssertIndex(indexes, "IX_CashierShifts_CashierEmployeeId_ShiftStatus_OpenedAtUtc", isUnique: false, null, "CashierEmployeeId,ShiftStatus,OpenedAtUtc");
        AssertIndex(indexes, "IX_CashierShifts_POSDeviceId_ShiftStatus", isUnique: false, null, "POSDeviceId,ShiftStatus");

        var reconciliationIndex = await database.QueryAsync(
            "SELECT i.name AS Name, i.is_unique AS IsUnique FROM sys.indexes AS i " +
            "WHERE i.object_id = OBJECT_ID('sales.CashDrawerReconciliations') AND i.index_id > 1");
        var uniqueShiftIndex = Assert.Single(reconciliationIndex);
        Assert.Equal("UX_CashDrawerReconciliations_CashierShiftId", (string)uniqueShiftIndex["Name"]!);
        Assert.Equal(true, uniqueShiftIndex["IsUnique"]);
    }

    [Fact]
    public async Task Cashier_Shift_Lifecycle_Should_Roundtrip_And_Enforce_Its_Active_And_Reconciliation_Keys()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPosShiftModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var cashierEmployeeId = Guid.NewGuid();
        var openedAt = clock.UtcNow.UtcDateTime;
        var shift = CashierShift.Open(
            cashierEmployeeId,
            Guid.NewGuid(),
            openedAt,
            openingCashAmount: 100m,
            createdOperationId: Guid.NewGuid());
        shift.RecordCashDrawerTransaction(
            CashDrawerTransactionType.CashIn,
            50m,
            cashierEmployeeId,
            openedAt.AddMinutes(10),
            Guid.NewGuid(),
            reason: "Extra float");
        context.Set<CashierShift>().Add(shift);
        await context.SaveChangesAsync();

        var openVersion = await ReadRowVersionAsync(database, shift.Id);
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO sales.CashierShifts (CashierShiftId, CashierEmployeeId, POSDeviceId, ShiftStatus, OpenedAtUtc, OpeningCashAmount, CreatedOperationId) " +
            $"VALUES ('{Guid.NewGuid()}', '{cashierEmployeeId}', '{Guid.NewGuid()}', 1, '{openedAt:o}', 0, '{Guid.NewGuid()}')"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.CashierShifts SET ShiftStatus = 9 WHERE CashierShiftId = '{shift.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sales.CashDrawerTransactions SET TransactionType = 9 WHERE CashierShiftId = '{shift.Id}'"));

        shift.BeginClosing();
        var closedAt = openedAt.AddHours(8);
        shift.CompleteClosing(
            cashierEmployeeId,
            closedAt,
            expectedCashAmount: 150m,
            countedCashAmount: 145m,
            differenceReason: "Short by 5");
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var stored = await context.Set<CashierShift>()
            .Include(x => x.CashDrawerTransactions)
            .Include(x => x.Reconciliation)
            .SingleAsync(x => x.Id == shift.Id);
        Assert.Equal(CashierShiftStatus.Closed, stored.Status);
        Assert.Equal(closedAt, stored.ClosedAtUtc);
        Assert.Equal(150m, stored.CalculateExpectedCashAmount());
        Assert.Equal(2, stored.CashDrawerTransactions.Count);
        Assert.NotNull(stored.Reconciliation);
        var reconciliation = stored.Reconciliation!;
        Assert.Equal(150m, reconciliation.ExpectedCashAmount);
        Assert.Equal(145m, reconciliation.CountedCashAmount);
        Assert.Equal(-5m, reconciliation.DifferenceAmount);
        Assert.Equal("Short by 5", reconciliation.DifferenceReason);
        Assert.Equal(cashierEmployeeId, reconciliation.ReconciledByEmployeeId);
        Assert.NotEqual(openVersion, await ReadRowVersionAsync(database, shift.Id));

        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO sales.CashDrawerReconciliations (CashDrawerReconciliationId, CashierShiftId, ExpectedCashAmount, CountedCashAmount, DifferenceAmount, ReconciledByEmployeeId, ReconciledAtUtc) " +
            $"VALUES ('{Guid.NewGuid()}', '{shift.Id}', 150, 145, -5, '{cashierEmployeeId}', '{closedAt:o}')"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM sales.CashierShifts WHERE CashierShiftId = '{shift.Id}'"));
    }

    private static bool IsColumnOf(string columnName, string tableName) => tableName switch
    {
        "CashierShifts" => columnName is
            "CashierShiftId" or "CashierEmployeeId" or "POSDeviceId" or "ShiftStatus" or "OpenedAtUtc" or
            "OpeningCashAmount" or "ClosedAtUtc" or "ClosedByEmployeeId" or "CreatedOperationId" or "RowVersion",
        "CashDrawerTransactions" => columnName is
            "CashDrawerTransactionId" or "CashierShiftId" or "TransactionType" or "Amount" or "SourceTransactionType" or
            "SourceTransactionId" or "RecordedByEmployeeId" or "RecordedAtUtc" or "Reason" or "OperationId",
        _ => columnName is
            "CashDrawerReconciliationId" or "CashierShiftId" or "ExpectedCashAmount" or "CountedCashAmount" or
            "DifferenceAmount" or "DifferenceReason" or "ReconciledByEmployeeId" or "ReconciledAtUtc" or "RowVersion"
    };

    private static void AssertIndex(
        IReadOnlyList<Dictionary<string, object?>> indexes,
        string name,
        bool isUnique,
        string? filter,
        string columns)
    {
        var index = Assert.Single(indexes, row => (string)row["Name"]! == name);
        Assert.Equal(isUnique, index["IsUnique"]);
        Assert.Equal(filter, index["Filter"]);
        Assert.Equal(columns, index["Columns"]);
    }

    private static BranchDbContext CreateContext(SqlServer2025TestDatabase database, FixedClock clock) =>
        new(new DbContextOptionsBuilder<BranchDbContext>()
            .UseSqlServer(database.ConnectionString)
            .Options, clock);

    private static async Task<byte[]> ReadRowVersionAsync(SqlServer2025TestDatabase database, Guid shiftId)
    {
        var row = Assert.Single(await database.QueryAsync(
            "SELECT RowVersion AS RowVersion FROM sales.CashierShifts " +
            $"WHERE CashierShiftId = '{shiftId}'"));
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
    /// يوفّر لحظة UTC ثابتة لبناء دورة حياة الوردية المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
