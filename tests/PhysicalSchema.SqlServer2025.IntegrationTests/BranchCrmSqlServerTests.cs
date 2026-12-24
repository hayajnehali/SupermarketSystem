using Branch.Infrastructure.Crm.Persistence;
using Branch.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود إسقاطات العميل وحساب الولاء وحدث نقاط الولاء في الفرع.
/// </summary>
public sealed class BranchCrmSqlServerTests
{
    private static readonly string[] Tables =
    [
        "crm.Customers",
        "crm.LoyaltyAccounts",
        "crm.LoyaltyPointTransactions"
    ];

    private static readonly Dictionary<string, string> PrimaryKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["crm.Customers"] = "PK_Customers",
        ["crm.LoyaltyAccounts"] = "PK_LoyaltyAccounts",
        ["crm.LoyaltyPointTransactions"] = "PK_LoyaltyPointTransactions"
    };

    private static readonly string[] ApprovedChecks =
    [
        "CK_LoyaltyAccounts_AccountStatus_Code",
        "CK_LoyaltyPointTransactions_TransactionType_Code",
        "CK_LoyaltyPointTransactions_SourceType_Code"
    ];

    // TD-32I §4 requires unique normalized phone, customer number and user id on the customer copy.
    private static readonly string[] UniqueIndexes =
    [
        "IX_Customers_CustomerNumber",
        "IX_Customers_NormalizedPhone",
        "IX_Customers_UserId",
        "IX_LoyaltyAccounts_CustomerId",
        "IX_LoyaltyPointTransactions_OperationId"
    ];

    [Fact]
    public async Task Approved_Columns_Keys_Checks_And_Unique_Indexes_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchCrmContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 21, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        foreach (var table in Tables)
            Assert.Equal(PrimaryKeys[table], await ReadPrimaryKeyNameAsync(database, table));

        var approved = ReadApprovedTableColumns();
        foreach (var table in Tables)
        {
            var columns = await ReadColumnsAsync(database, table);
            var expected = approved[table];
            Assert.Equal(expected.Count, columns.Count);
            foreach (var column in columns)
            {
                var name = (string)column["Name"]!;
                Assert.True(expected.TryGetValue(name, out var definition), $"Unexpected column {table}.{name}");
                Assert.Equal(definition.Type, FormatSqlType(column));
                Assert.Equal(definition.Nullable, (bool)column["IsNullable"]!);
            }
        }

        var tableList = string.Join(", ", Tables.Select(t => $"OBJECT_ID('{t}')"));
        var checks = await database.QueryAsync(
            $"SELECT name AS Name FROM sys.check_constraints WHERE parent_object_id IN ({tableList})");
        Assert.Equal(ApprovedChecks.Order(), checks.Select(x => (string)x["Name"]!).Order());

        // No Branch CHECK is configured for crm.Customers.CustomerStatus: TD-37 scopes it to Central only.
        Assert.DoesNotContain(checks, check => (string)check["Name"]! == "CK_Customers_CustomerStatus_Code");

        var alternateKeys = await database.QueryAsync(
            "SELECT name AS Name FROM sys.key_constraints " +
            $"WHERE parent_object_id IN ({tableList}) AND type = 'UQ'");
        Assert.Empty(alternateKeys);

        var indexes = await database.QueryAsync(
            "SELECT i.name AS Name, i.is_unique AS IsUnique FROM sys.indexes AS i " +
            $"WHERE i.object_id IN ({tableList}) AND i.is_primary_key = 0 AND i.is_unique_constraint = 0");
        Assert.Equal(UniqueIndexes.Order(),
            indexes.Where(x => (bool)x["IsUnique"]!).Select(x => (string)x["Name"]!).Order());
        Assert.Empty(indexes.Where(x => !(bool)x["IsUnique"]!));

        var foreignKeys = await database.QueryAsync(
            "SELECT fk.name AS Name FROM sys.foreign_keys AS fk " +
            $"WHERE fk.parent_object_id IN ({tableList})");
        Assert.Empty(foreignKeys);
    }

    [Fact]
    public async Task Crm_Projections_Should_Roundtrip_And_Enforce_Approved_Constraints()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchCrmModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 22, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var now = clock.UtcNow.UtcDateTime;
        var customerId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var loyaltyAccountId = Guid.NewGuid();
        var transactionId = Guid.NewGuid();
        var operationId = Guid.NewGuid();
        var sourceTransactionId = Guid.NewGuid();

        var customer = New<BranchCustomerProjection>();
        Set(customer, nameof(BranchCustomerProjection.CustomerId), customerId);
        Set(customer, nameof(BranchCustomerProjection.UserId), userId);
        Set(customer, nameof(BranchCustomerProjection.CustomerNumber), "CUS-000001");
        Set(customer, nameof(BranchCustomerProjection.FullName), "Customer One");
        Set(customer, nameof(BranchCustomerProjection.NormalizedPhone), "+962790000001");
        Set(customer, nameof(BranchCustomerProjection.PhoneVerifiedAtUtc), null);
        Set(customer, nameof(BranchCustomerProjection.Email), null);
        Set(customer, nameof(BranchCustomerProjection.CustomerStatus), (byte)1);
        Set(customer, nameof(BranchCustomerProjection.CreatedAtUtc), now);
        Set(customer, nameof(BranchCustomerProjection.UpdatedAtUtc), null);
        context.Set<BranchCustomerProjection>().Add(customer);

        var loyaltyAccount = New<BranchLoyaltyAccountProjection>();
        Set(loyaltyAccount, nameof(BranchLoyaltyAccountProjection.LoyaltyAccountId), loyaltyAccountId);
        Set(loyaltyAccount, nameof(BranchLoyaltyAccountProjection.CustomerId), customerId);
        Set(loyaltyAccount, nameof(BranchLoyaltyAccountProjection.AccountStatus), (byte)1);
        Set(loyaltyAccount, nameof(BranchLoyaltyAccountProjection.CurrentPointsBalance), 12.5m);
        Set(loyaltyAccount, nameof(BranchLoyaltyAccountProjection.UpdatedAtUtc), now);
        context.Set<BranchLoyaltyAccountProjection>().Add(loyaltyAccount);

        var transaction = New<BranchLoyaltyPointTransactionProjection>();
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.LoyaltyPointTransactionId), transactionId);
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.LoyaltyAccountId), loyaltyAccountId);
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.TransactionType), (byte)1);
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.PointsDelta), 12.5m);
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.MonetaryValue), null);
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.SourceType), (byte)1);
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.SourceTransactionId), sourceTransactionId);
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.RuleVersion), 7L);
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.OccurredAtUtc), now);
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.OperationId), operationId);
        Set(transaction, nameof(BranchLoyaltyPointTransactionProjection.Reason), null);
        context.Set<BranchLoyaltyPointTransactionProjection>().Add(transaction);

        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var storedCustomer = await context.Set<BranchCustomerProjection>()
            .SingleAsync(x => x.CustomerId == customerId);
        Assert.Equal(userId, storedCustomer.UserId);
        Assert.Equal("CUS-000001", storedCustomer.CustomerNumber);
        Assert.Equal("Customer One", storedCustomer.FullName);
        Assert.Equal("+962790000001", storedCustomer.NormalizedPhone);
        Assert.Null(storedCustomer.PhoneVerifiedAtUtc);
        Assert.Null(storedCustomer.Email);
        Assert.Equal((byte)1, storedCustomer.CustomerStatus);
        Assert.Equal(now, storedCustomer.CreatedAtUtc);
        Assert.Null(storedCustomer.UpdatedAtUtc);

        var storedAccount = await context.Set<BranchLoyaltyAccountProjection>()
            .SingleAsync(x => x.LoyaltyAccountId == loyaltyAccountId);
        Assert.Equal(customerId, storedAccount.CustomerId);
        Assert.Equal((byte)1, storedAccount.AccountStatus);
        Assert.Equal(12.5m, storedAccount.CurrentPointsBalance);
        Assert.Equal(now, storedAccount.UpdatedAtUtc);

        var storedTransaction = await context.Set<BranchLoyaltyPointTransactionProjection>()
            .SingleAsync(x => x.LoyaltyPointTransactionId == transactionId);
        Assert.Equal(loyaltyAccountId, storedTransaction.LoyaltyAccountId);
        Assert.Equal((byte)1, storedTransaction.TransactionType);
        Assert.Equal(12.5m, storedTransaction.PointsDelta);
        Assert.Null(storedTransaction.MonetaryValue);
        Assert.Equal((byte)1, storedTransaction.SourceType);
        Assert.Equal(sourceTransactionId, storedTransaction.SourceTransactionId);
        Assert.Equal(7L, storedTransaction.RuleVersion);
        Assert.Equal(now, storedTransaction.OccurredAtUtc);
        Assert.Equal(operationId, storedTransaction.OperationId);
        Assert.Null(storedTransaction.Reason);

        var beforeUpdate = await database.QueryAsync(
            $"SELECT RowVersion AS Value FROM crm.Customers WHERE CustomerId = '{customerId}'");
        await database.ExecuteAsync(
            $"UPDATE crm.Customers SET FullName = N'Customer One Updated' WHERE CustomerId = '{customerId}'");
        var afterUpdate = await database.QueryAsync(
            $"SELECT RowVersion AS Value FROM crm.Customers WHERE CustomerId = '{customerId}'");
        Assert.NotEqual((byte[])beforeUpdate[0]["Value"]!, (byte[])afterUpdate[0]["Value"]!);

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE crm.LoyaltyAccounts SET AccountStatus = 3 WHERE LoyaltyAccountId = '{loyaltyAccountId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE crm.LoyaltyPointTransactions SET TransactionType = 7 " +
            $"WHERE LoyaltyPointTransactionId = '{transactionId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE crm.LoyaltyPointTransactions SET SourceType = 6 " +
            $"WHERE LoyaltyPointTransactionId = '{transactionId}'"));

        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO crm.Customers (CustomerId, UserId, CustomerNumber, FullName, NormalizedPhone, " +
            "PhoneVerifiedAtUtc, Email, CustomerStatus, CreatedAtUtc, UpdatedAtUtc) VALUES " +
            $"('{Guid.NewGuid()}', '{Guid.NewGuid()}', N'CUS-000001', N'Duplicate Number', N'+962790000009', " +
            $"NULL, NULL, 1, '{now:O}', NULL)"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO crm.Customers (CustomerId, UserId, CustomerNumber, FullName, NormalizedPhone, " +
            "PhoneVerifiedAtUtc, Email, CustomerStatus, CreatedAtUtc, UpdatedAtUtc) VALUES " +
            $"('{Guid.NewGuid()}', '{Guid.NewGuid()}', N'CUS-000002', N'Duplicate Phone', N'+962790000001', " +
            $"NULL, NULL, 1, '{now:O}', NULL)"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO crm.Customers (CustomerId, UserId, CustomerNumber, FullName, NormalizedPhone, " +
            "PhoneVerifiedAtUtc, Email, CustomerStatus, CreatedAtUtc, UpdatedAtUtc) VALUES " +
            $"('{Guid.NewGuid()}', '{userId}', N'CUS-000003', N'Duplicate User', N'+962790000010', " +
            $"NULL, NULL, 1, '{now:O}', NULL)"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO crm.LoyaltyAccounts (LoyaltyAccountId, CustomerId, AccountStatus, " +
            "CurrentPointsBalance, UpdatedAtUtc) VALUES " +
            $"('{Guid.NewGuid()}', '{customerId}', 1, 0, '{now:O}')"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO crm.LoyaltyPointTransactions (LoyaltyPointTransactionId, LoyaltyAccountId, " +
            "TransactionType, PointsDelta, MonetaryValue, SourceType, SourceTransactionId, RuleVersion, " +
            "OccurredAtUtc, OperationId, Reason) VALUES " +
            $"('{Guid.NewGuid()}', '{loyaltyAccountId}', 1, 1, NULL, 1, '{Guid.NewGuid()}', 7, '{now:O}', " +
            $"'{operationId}', NULL)"));
    }

    private static Dictionary<string, Dictionary<string, (string Type, bool Nullable)>> ReadApprovedTableColumns()
    {
        var result = new Dictionary<string, Dictionary<string, (string Type, bool Nullable)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in Tables)
            result[table] = new Dictionary<string, (string Type, bool Nullable)>(StringComparer.OrdinalIgnoreCase);
        var repositoryRoot = FindRepositoryRoot();
        using var csv = new TextFieldParser(Path.Combine(repositoryRoot, "docs", "technical-design",
            "approval-packages", "branch-column-source-register.csv"));
        csv.SetDelimiters(",");
        csv.HasFieldsEnclosedInQuotes = true;
        csv.ReadFields();
        while (!csv.EndOfData)
        {
            var row = csv.ReadFields()!;
            if (!result.TryGetValue(row[0], out var columns)) continue;
            var storeType = row[3].Split(" COLLATE ", StringSplitOptions.TrimEntries)[0];
            columns[row[2]] = (storeType, row[4].Equals("Yes", StringComparison.OrdinalIgnoreCase));
        }
        return result;
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln"))) return directory.FullName;
        throw new DirectoryNotFoundException("Repository root not found.");
    }

    private static T New<T>() where T : class => (T)Activator.CreateInstance(typeof(T), nonPublic: true)!;

    private static void Set(object entity, string propertyName, object? value) =>
        entity.GetType().GetProperty(propertyName)!.SetValue(entity, value);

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
            "SELECT c.name AS Name, t.name AS TypeName, c.max_length AS MaxLength, c.precision AS [Precision], " +
            "c.scale AS Scale, c.is_nullable AS IsNullable " +
            "FROM sys.columns AS c JOIN sys.types AS t ON t.user_type_id = c.user_type_id " +
            $"WHERE c.object_id = OBJECT_ID('{table}')");

    private static string FormatSqlType(Dictionary<string, object?> column)
    {
        var typeName = (string)column["TypeName"]!;
        var maxLength = Convert.ToInt32(column["MaxLength"]);
        var precision = Convert.ToInt32(column["Precision"]);
        var scale = Convert.ToInt32(column["Scale"]);
        return typeName switch
        {
            "timestamp" => "rowversion",
            "nvarchar" => maxLength == -1 ? "nvarchar(max)" : $"nvarchar({maxLength / 2})",
            "binary" => $"binary({maxLength})",
            "char" => $"char({maxLength})",
            "decimal" => $"decimal({precision},{scale})",
            "datetime2" => $"datetime2({scale})",
            _ => typeName
        };
    }

    private static BranchDbContext CreateContext(SqlServer2025TestDatabase database, FixedClock clock) =>
        new(new DbContextOptionsBuilder<BranchDbContext>()
            .UseSqlServer(database.ConnectionString)
            .Options, clock);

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
    /// يوفّر لحظة UTC ثابتة لدورة حياة إسقاطات العميل والولاء المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
