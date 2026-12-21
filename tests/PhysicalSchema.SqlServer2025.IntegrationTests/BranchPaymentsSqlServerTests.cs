using Branch.Domain.Pos.Payments;
using Branch.Domain.Pos.Sales;
using Branch.Domain.Pos.Shifts;
using Branch.Infrastructure.Payments.PaymentMethods.Persistence;
using Branch.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود طرق الدفع ومعاملات الدفع المحلية في الفرع.
/// </summary>
public sealed class BranchPaymentsSqlServerTests
{
    private static readonly string[] Tables =
    [
        "payments.PaymentMethods",
        "payments.PaymentTransactions"
    ];

    private static readonly Dictionary<string, string> PrimaryKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["payments.PaymentMethods"] = "PK_PaymentMethods",
        ["payments.PaymentTransactions"] = "PK_PaymentTransactions"
    };

    private static readonly string[] ApprovedChecks =
    [
        "CK_PaymentMethods_MethodType_Code",
        "CK_PaymentMethods_IntegrationMode_Code",
        "CK_PaymentTransactions_TransactionStatus_Code",
        "CK_PaymentTransactions_SourceType_Code",
        "CK_PaymentTransactions_ConfirmationSource_Code",
        "CK_PaymentTransactions_Amount_Positive"
    ];

    private static readonly string[] UniqueIndexes =
    [
        "UX_PaymentMethods_PaymentMethodCode",
        "UX_PaymentTransactions_IdempotencyKey"
    ];

    private static readonly string[] ForeignKeyPairs =
    [
        "payments.PaymentTransactions>payments.PaymentMethods",
        "payments.PaymentTransactions>sales.SalesInvoices"
    ];

    [Fact]
    public async Task Approved_Columns_Keys_Checks_Indexes_And_Foreign_Keys_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPaymentsContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 11, 0, 0, TimeSpan.Zero));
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

        var indexes = await database.QueryAsync(
            "SELECT i.name AS Name FROM sys.indexes AS i " +
            $"WHERE i.object_id IN ({tableList}) AND i.is_unique = 1 AND i.is_primary_key = 0 AND i.is_unique_constraint = 0");
        Assert.Equal(UniqueIndexes.Order(), indexes.Select(x => (string)x["Name"]!).Order());

        var foreignKeys = await database.QueryAsync(
            "SELECT OBJECT_SCHEMA_NAME(fk.parent_object_id) + '.' + OBJECT_NAME(fk.parent_object_id) AS Dependent, " +
            "OBJECT_SCHEMA_NAME(fk.referenced_object_id) + '.' + OBJECT_NAME(fk.referenced_object_id) AS Principal, " +
            "fk.delete_referential_action_desc AS [Action] FROM sys.foreign_keys AS fk " +
            $"WHERE fk.parent_object_id IN ({tableList})");
        Assert.Equal(ForeignKeyPairs.Order(), foreignKeys
            .Select(x => $"{(string)x["Dependent"]!}>{(string)x["Principal"]!}").Order());
        Assert.All(foreignKeys, fk => Assert.Equal("NO_ACTION", (string)fk["Action"]!));
    }

    [Fact]
    public async Task Payment_Should_Roundtrip_And_Enforce_Approved_Constraints()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPaymentsModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var now = clock.UtcNow.UtcDateTime;
        var branchId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var paymentMethodId = Guid.NewGuid();
        var paymentMethod = New<BranchPaymentMethodProjection>();
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.PaymentMethodId), paymentMethodId);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.PaymentMethodCode), "CASH");
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.Name), "Cash");
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.MethodType), (byte)1);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.PaymentProviderAccountId), null);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.IntegrationMode), (byte)1);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.IsAllowedOffline), true);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.IsActive), true);
        Set(paymentMethod, nameof(BranchPaymentMethodProjection.CreatedAtUtc), now);
        context.Set<BranchPaymentMethodProjection>().Add(paymentMethod);

        var shift = CashierShift.Open(employeeId, deviceId, now.AddMinutes(-10), 100m, Guid.NewGuid());
        context.Set<CashierShift>().Add(shift);
        await context.SaveChangesAsync();
        var invoiceId = Guid.NewGuid();
        await database.ExecuteAsync(
            "INSERT INTO sales.SalesInvoices (SalesInvoiceId, InvoiceNumber, SequenceYear, SequenceNumber, " +
            "CashierShiftId, CashierEmployeeId, POSDeviceId, CustomerId, InvoiceStatus, CurrencyCode, " +
            "SubtotalAmount, DiscountAmount, FinalAmount, CreatedAtUtc, CompletedAtUtc, CancelledAtUtc, " +
            "CancelledByEmployeeId, CancellationReason, OperationId) " +
            $"VALUES ('{invoiceId}', 'BR01-2026-000001', 2026, 1, '{shift.Id}', '{employeeId}', '{deviceId}', " +
            $"NULL, 1, 'JOD', 0, 0, 0, '{now:O}', NULL, NULL, NULL, NULL, '{Guid.NewGuid()}')");

        var idempotencyKey = Guid.NewGuid();
        var payment = PaymentTransaction.InitiatePos(branchId, shift.Id, deviceId, paymentMethodId, invoiceId,
            15m, "JOD", idempotencyKey, now);
        payment.MarkPending();
        payment.ConfirmByCashier(employeeId, now.AddSeconds(5), "TERMINAL-REF-1");
        var entry = context.Set<PaymentTransaction>().Add(payment);
        entry.Property("PersistedBranchId").CurrentValue = branchId;
        entry.Property("SourceBranchId").CurrentValue = branchId;
        entry.Property("SourceRecordId").CurrentValue = payment.Id;
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        var storedMethod = await context.Set<BranchPaymentMethodProjection>()
            .SingleAsync(x => x.PaymentMethodId == paymentMethodId);
        Assert.Equal("CASH", storedMethod.PaymentMethodCode);
        Assert.Equal("Cash", storedMethod.Name);
        Assert.Equal((byte)1, storedMethod.MethodType);
        Assert.Equal((byte)1, storedMethod.IntegrationMode);
        Assert.True(storedMethod.IsAllowedOffline);
        Assert.True(storedMethod.IsActive);

        var stored = await context.Set<PaymentTransaction>().SingleAsync(x => x.Id == payment.Id);
        Assert.Equal(PaymentSourceType.PosInvoice, stored.SourceType);
        Assert.Equal(PaymentTransactionStatus.Confirmed, stored.TransactionStatus);
        Assert.Equal(PaymentConfirmationSource.CashierRecorded, stored.ConfirmationSource);
        Assert.Equal(paymentMethodId, stored.PaymentMethodId);
        Assert.Equal(invoiceId, stored.SourceTransactionId);
        Assert.Equal(15m, stored.Amount);
        Assert.Equal("JOD", stored.CurrencyCode);
        Assert.Equal(idempotencyKey, stored.IdempotencyKey);
        Assert.Equal("TERMINAL-REF-1", stored.ExternalReference);
        Assert.Equal(employeeId, stored.ConfirmedByEmployeeId);
        var loadedEntry = context.Entry(stored);
        Assert.Equal(branchId, loadedEntry.Property("PersistedBranchId").CurrentValue);
        Assert.Equal(branchId, loadedEntry.Property("SourceBranchId").CurrentValue);
        Assert.Equal(stored.Id, loadedEntry.Property("SourceRecordId").CurrentValue);

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE payments.PaymentMethods SET MethodType = 9 WHERE PaymentMethodId = '{paymentMethodId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE payments.PaymentMethods SET IntegrationMode = 9 WHERE PaymentMethodId = '{paymentMethodId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE payments.PaymentTransactions SET TransactionStatus = 9 WHERE PaymentTransactionId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE payments.PaymentTransactions SET SourceType = 2 WHERE PaymentTransactionId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE payments.PaymentTransactions SET ConfirmationSource = 2 WHERE PaymentTransactionId = '{stored.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE payments.PaymentTransactions SET Amount = 0 WHERE PaymentTransactionId = '{stored.Id}'"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO payments.PaymentMethods (PaymentMethodId, PaymentMethodCode, Name, MethodType, " +
            "PaymentProviderAccountId, IntegrationMode, IsAllowedOffline, IsActive, CreatedAtUtc) " +
            $"VALUES (NEWID(), 'CASH', N'Duplicate', 1, NULL, 1, 1, 1, '{now:O}')"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO payments.PaymentTransactions (PaymentTransactionId, PaymentMethodId, " +
            "PaymentProviderAccountId, SourceType, SourceTransactionId, BranchId, Amount, CurrencyCode, " +
            "TransactionStatus, ExternalReference, IdempotencyKey, InitiatedAtUtc, ConfirmedAtUtc, " +
            "ConfirmationSource, ConfirmedByEmployeeId, FailureCode, FailureDescription, SourceBranchId, SourceRecordId) " +
            $"VALUES (NEWID(), '{paymentMethodId}', NULL, 1, '{invoiceId}', '{branchId}', 15, 'JOD', 3, NULL, " +
            $"'{idempotencyKey}', '{now:O}', NULL, 1, NULL, NULL, NULL, '{branchId}', NEWID())"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "INSERT INTO payments.PaymentTransactions (PaymentTransactionId, PaymentMethodId, " +
            "PaymentProviderAccountId, SourceType, SourceTransactionId, BranchId, Amount, CurrencyCode, " +
            "TransactionStatus, ExternalReference, IdempotencyKey, InitiatedAtUtc, ConfirmedAtUtc, " +
            "ConfirmationSource, ConfirmedByEmployeeId, FailureCode, FailureDescription, SourceBranchId, SourceRecordId) " +
            $"VALUES (NEWID(), '{Guid.NewGuid()}', NULL, 1, '{invoiceId}', '{branchId}', 15, 'JOD', 1, NULL, " +
            $"NEWID(), '{now:O}', NULL, 1, NULL, NULL, NULL, '{branchId}', NEWID())"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "INSERT INTO payments.PaymentTransactions (PaymentTransactionId, PaymentMethodId, " +
            "PaymentProviderAccountId, SourceType, SourceTransactionId, BranchId, Amount, CurrencyCode, " +
            "TransactionStatus, ExternalReference, IdempotencyKey, InitiatedAtUtc, ConfirmedAtUtc, " +
            "ConfirmationSource, ConfirmedByEmployeeId, FailureCode, FailureDescription, SourceBranchId, SourceRecordId) " +
            $"VALUES (NEWID(), '{paymentMethodId}', NULL, 1, '{Guid.NewGuid()}', '{branchId}', 15, 'JOD', 1, NULL, " +
            $"NEWID(), '{now:O}', NULL, 1, NULL, NULL, NULL, '{branchId}', NEWID())"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM payments.PaymentMethods WHERE PaymentMethodId = '{paymentMethodId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM sales.SalesInvoices WHERE SalesInvoiceId = '{invoiceId}'"));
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
            "nvarchar" => $"nvarchar({maxLength / 2})",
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
    /// يوفّر لحظة UTC ثابتة لبناء دورة حياة الدفع المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
