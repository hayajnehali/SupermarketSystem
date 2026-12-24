using Branch.Infrastructure.Online.Persistence;
using Branch.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود أمر الشراء وبنيده وحجزه وتفاصيل توصيله في الفرع.
/// </summary>
public sealed class BranchOnlineSqlServerTests
{
    private static readonly string[] Tables =
    [
        "online.Orders",
        "online.OrderLines",
        "online.OrderReservations",
        "online.OrderDeliveryDetails"
    ];

    private static readonly Dictionary<string, string> PrimaryKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["online.Orders"] = "PK_Orders",
        ["online.OrderLines"] = "PK_OrderLines",
        ["online.OrderReservations"] = "PK_OrderReservations",
        ["online.OrderDeliveryDetails"] = "PK_OrderDeliveryDetails"
    };

    // TD-32I §15 scopes the three order code CHECKs to "Central and Branch order projection";
    // the two OrderReservations code CHECKs are Central-only.
    private static readonly string[] ApprovedChecks =
    [
        "CK_Orders_FulfillmentType_Code",
        "CK_Orders_OrderStatus_Code",
        "CK_Orders_SourceType_Code"
    ];

    private static readonly string[] AlternateKeys =
    [
        "AK_OrderLines_Order_Line",
        "AK_OrderReservations_Reservation_Order",
        "AK_Orders_Order_Branch",
        "AK_Orders_Order_Customer"
    ];

    private static readonly string[] UniqueIndexes =
    [
        "IX_OrderDeliveryDetails_OrderId",
        "IX_OrderReservations_OperationId",
        "IX_OrderReservations_OrderId",
        "IX_Orders_OrderNumber"
    ];

    private static readonly string[] SupportingIndexes =
    [
        "IX_OrderReservations_ReservationStatus_ExpiresAtUtc",
        "IX_Orders_BranchId_OrderStatus_CreatedAtUtc",
        "IX_Orders_CustomerId_CreatedAtUtc"
    ];

    [Fact]
    public async Task Approved_Columns_Keys_Checks_And_Indexes_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchOnlineContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 24, 9, 0, 0, TimeSpan.Zero));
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

        var alternateKeys = await database.QueryAsync(
            "SELECT name AS Name FROM sys.key_constraints " +
            $"WHERE parent_object_id IN ({tableList}) AND type = 'UQ'");
        Assert.Equal(AlternateKeys.Order(), alternateKeys.Select(x => (string)x["Name"]!).Order());

        var indexes = await database.QueryAsync(
            "SELECT i.name AS Name, i.is_unique AS IsUnique FROM sys.indexes AS i " +
            $"WHERE i.object_id IN ({tableList}) AND i.is_primary_key = 0 AND i.is_unique_constraint = 0");
        Assert.Equal(UniqueIndexes.Order(),
            indexes.Where(x => (bool)x["IsUnique"]!).Select(x => (string)x["Name"]!).Order());
        Assert.Equal(SupportingIndexes.Order(),
            indexes.Where(x => !(bool)x["IsUnique"]!).Select(x => (string)x["Name"]!).Order());

        // TD-32I §8.1 keeps the customer/branch/child FKs Central-local and §8.5 keeps Branch-side
        // order identifiers as correlations, so the Branch projection copy carries no foreign keys.
        var foreignKeys = await database.QueryAsync(
            "SELECT fk.name AS Name FROM sys.foreign_keys AS fk " +
            $"WHERE fk.parent_object_id IN ({tableList})");
        Assert.Empty(foreignKeys);
    }

    [Fact]
    public async Task Assigned_Order_Projection_Should_Roundtrip_And_Enforce_Approved_Constraints()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchOnlineModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var now = clock.UtcNow.UtcDateTime;
        var orderId = Guid.NewGuid();
        var otherOrderId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        var operationId = Guid.NewGuid();
        var deliveryDetailId = Guid.NewGuid();
        var firstLineId = Guid.NewGuid();
        var secondLineId = Guid.NewGuid();

        var order = New<BranchOrderProjection>();
        Set(order, nameof(BranchOrderProjection.OrderId), orderId);
        Set(order, nameof(BranchOrderProjection.OrderNumber), "ORD-000001");
        Set(order, nameof(BranchOrderProjection.CustomerId), customerId);
        Set(order, nameof(BranchOrderProjection.BranchId), branchId);
        Set(order, nameof(BranchOrderProjection.SourceType), (byte)1);
        Set(order, nameof(BranchOrderProjection.FulfillmentType), (byte)1);
        Set(order, nameof(BranchOrderProjection.OrderStatus), (byte)3);
        Set(order, nameof(BranchOrderProjection.CurrencyCode), "JOD");
        Set(order, nameof(BranchOrderProjection.SubtotalAmount), 10.000m);
        Set(order, nameof(BranchOrderProjection.DiscountAmount), 1.000m);
        Set(order, nameof(BranchOrderProjection.DeliveryFeeAmount), 2.500m);
        Set(order, nameof(BranchOrderProjection.LoyaltyRedemptionAmount), 0.500m);
        Set(order, nameof(BranchOrderProjection.FinalAmount), 11.000m);
        Set(order, nameof(BranchOrderProjection.ConfirmedAtUtc), now);
        Set(order, nameof(BranchOrderProjection.CreatedAtUtc), now);
        context.Set<BranchOrderProjection>().Add(order);

        context.Set<BranchOrderLineProjection>().Add(NewLine(firstLineId, orderId, "SKU-1", 2.000m, 5.000m, 10.000m, 0.000m, 10.000m));
        context.Set<BranchOrderLineProjection>().Add(NewLine(secondLineId, orderId, "SKU-2", 1.000m, 1.500m, 1.500m, 1.500m, 0.000m));

        var reservation = New<BranchOrderReservationProjection>();
        Set(reservation, nameof(BranchOrderReservationProjection.OrderReservationId), reservationId);
        Set(reservation, nameof(BranchOrderReservationProjection.OrderId), orderId);
        Set(reservation, nameof(BranchOrderReservationProjection.ReservationStatus), (byte)1);
        Set(reservation, nameof(BranchOrderReservationProjection.RequestedAtUtc), now);
        Set(reservation, nameof(BranchOrderReservationProjection.ExpiresAtUtc), now.AddMinutes(15));
        Set(reservation, nameof(BranchOrderReservationProjection.PaymentConfirmedAtUtc), null);
        Set(reservation, nameof(BranchOrderReservationProjection.ReleasedAtUtc), null);
        Set(reservation, nameof(BranchOrderReservationProjection.ReleaseReason), null);
        Set(reservation, nameof(BranchOrderReservationProjection.OperationId), operationId);
        context.Set<BranchOrderReservationProjection>().Add(reservation);

        var deliveryDetail = New<BranchOrderDeliveryDetailProjection>();
        Set(deliveryDetail, nameof(BranchOrderDeliveryDetailProjection.OrderDeliveryDetailId), deliveryDetailId);
        Set(deliveryDetail, nameof(BranchOrderDeliveryDetailProjection.OrderId), orderId);
        Set(deliveryDetail, nameof(BranchOrderDeliveryDetailProjection.DeliveryCityId), Guid.NewGuid());
        Set(deliveryDetail, nameof(BranchOrderDeliveryDetailProjection.DeliveryAreaId), Guid.NewGuid());
        Set(deliveryDetail, nameof(BranchOrderDeliveryDetailProjection.AddressDetails), "Street 1, Building 4");
        Set(deliveryDetail, nameof(BranchOrderDeliveryDetailProjection.CustomerContactName), "Customer One");
        Set(deliveryDetail, nameof(BranchOrderDeliveryDetailProjection.CustomerContactPhone), "+962790000001");
        Set(deliveryDetail, nameof(BranchOrderDeliveryDetailProjection.DeliveryInstructions), "Call on arrival");
        context.Set<BranchOrderDeliveryDetailProjection>().Add(deliveryDetail);

        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var storedOrder = await context.Set<BranchOrderProjection>().SingleAsync(x => x.OrderId == orderId);
        Assert.Equal("ORD-000001", storedOrder.OrderNumber);
        Assert.Equal(customerId, storedOrder.CustomerId);
        Assert.Equal(branchId, storedOrder.BranchId);
        Assert.Equal((byte)1, storedOrder.SourceType);
        Assert.Equal((byte)1, storedOrder.FulfillmentType);
        Assert.Equal((byte)3, storedOrder.OrderStatus);
        Assert.Equal("JOD", storedOrder.CurrencyCode);
        Assert.Equal(10.000m, storedOrder.SubtotalAmount);
        Assert.Equal(1.000m, storedOrder.DiscountAmount);
        Assert.Equal(2.500m, storedOrder.DeliveryFeeAmount);
        Assert.Equal(0.500m, storedOrder.LoyaltyRedemptionAmount);
        Assert.Equal(11.000m, storedOrder.FinalAmount);
        Assert.Equal(now, storedOrder.ConfirmedAtUtc);
        Assert.Equal(now, storedOrder.CreatedAtUtc);

        var storedLines = await context.Set<BranchOrderLineProjection>()
            .Where(x => x.OrderId == orderId)
            .OrderBy(x => x.SKU)
            .ToListAsync();
        Assert.Equal(2, storedLines.Count);
        Assert.Equal("SKU-1", storedLines[0].SKU);
        Assert.Equal(10.000m, storedLines[0].GrossLineAmount);
        Assert.Equal("Product Two", storedLines[1].ProductName);
        Assert.Equal(0.000m, storedLines[1].NetLineAmount);

        var storedReservation = await context.Set<BranchOrderReservationProjection>()
            .SingleAsync(x => x.OrderReservationId == reservationId);
        Assert.Equal(orderId, storedReservation.OrderId);
        Assert.Equal((byte)1, storedReservation.ReservationStatus);
        Assert.Equal(now, storedReservation.RequestedAtUtc);
        Assert.Equal(now.AddMinutes(15), storedReservation.ExpiresAtUtc);
        Assert.Null(storedReservation.PaymentConfirmedAtUtc);
        Assert.Null(storedReservation.ReleasedAtUtc);
        Assert.Null(storedReservation.ReleaseReason);
        Assert.Equal(operationId, storedReservation.OperationId);

        var storedDetail = await context.Set<BranchOrderDeliveryDetailProjection>()
            .SingleAsync(x => x.OrderDeliveryDetailId == deliveryDetailId);
        Assert.Equal(orderId, storedDetail.OrderId);
        Assert.Equal("Street 1, Building 4", storedDetail.AddressDetails);
        Assert.Equal("Customer One", storedDetail.CustomerContactName);
        Assert.Equal("+962790000001", storedDetail.CustomerContactPhone);
        Assert.Equal("Call on arrival", storedDetail.DeliveryInstructions);

        var beforeUpdate = await database.QueryAsync(
            $"SELECT RowVersion AS Value FROM online.Orders WHERE OrderId = '{orderId}'");
        await database.ExecuteAsync(
            $"UPDATE online.Orders SET FinalAmount = 12.000 WHERE OrderId = '{orderId}'");
        var afterUpdate = await database.QueryAsync(
            $"SELECT RowVersion AS Value FROM online.Orders WHERE OrderId = '{orderId}'");
        Assert.NotEqual((byte[])beforeUpdate[0]["Value"]!, (byte[])afterUpdate[0]["Value"]!);

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE online.Orders SET SourceType = 4 WHERE OrderId = '{orderId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE online.Orders SET FulfillmentType = 3 WHERE OrderId = '{orderId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE online.Orders SET OrderStatus = 11 WHERE OrderId = '{orderId}'"));

        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO online.Orders (OrderId, OrderNumber, CustomerId, BranchId, SourceType, " +
            "FulfillmentType, OrderStatus, CurrencyCode, SubtotalAmount, DiscountAmount, " +
            "DeliveryFeeAmount, LoyaltyRedemptionAmount, FinalAmount, ConfirmedAtUtc, CreatedAtUtc) VALUES " +
            $"('{Guid.NewGuid()}', N'ORD-000001', '{Guid.NewGuid()}', '{Guid.NewGuid()}', 1, 1, 1, 'JOD', " +
            $"0, 0, 0, 0, 0, NULL, '{now:O}')"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO online.OrderReservations (OrderReservationId, OrderId, ReservationStatus, " +
            "RequestedAtUtc, ExpiresAtUtc, PaymentConfirmedAtUtc, ReleasedAtUtc, ReleaseReason, OperationId) " +
            $"VALUES ('{Guid.NewGuid()}', '{orderId}', 1, '{now:O}', '{now.AddMinutes(15):O}', NULL, NULL, NULL, " +
            $"'{Guid.NewGuid()}')"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO online.OrderReservations (OrderReservationId, OrderId, ReservationStatus, " +
            "RequestedAtUtc, ExpiresAtUtc, PaymentConfirmedAtUtc, ReleasedAtUtc, ReleaseReason, OperationId) " +
            $"VALUES ('{Guid.NewGuid()}', '{otherOrderId}', 1, '{now:O}', '{now.AddMinutes(15):O}', NULL, NULL, NULL, " +
            $"'{operationId}')"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO online.OrderDeliveryDetails (OrderDeliveryDetailId, OrderId, DeliveryCityId, " +
            "DeliveryAreaId, AddressDetails, CustomerContactName, CustomerContactPhone, DeliveryInstructions) " +
            $"VALUES ('{Guid.NewGuid()}', '{orderId}', NULL, NULL, NULL, NULL, NULL, NULL)"));

        // Branch projection evidence: no local FK to crm.Customers and no Branch copy of the
        // Central-only OrderReservations code CHECKs (TD-32I §8.1/§8.5 and §15).
        var unknownCustomerId = Guid.NewGuid();
        await database.ExecuteAsync(
            "INSERT INTO online.Orders (OrderId, OrderNumber, CustomerId, BranchId, SourceType, " +
            "FulfillmentType, OrderStatus, CurrencyCode, SubtotalAmount, DiscountAmount, " +
            "DeliveryFeeAmount, LoyaltyRedemptionAmount, FinalAmount, ConfirmedAtUtc, CreatedAtUtc) VALUES " +
            $"('{otherOrderId}', N'ORD-000002', '{unknownCustomerId}', '{branchId}', 3, 2, 1, 'JOD', " +
            $"5.000, 0, 0, 0, 5.000, NULL, '{now:O}')");
        await database.ExecuteAsync(
            "INSERT INTO online.OrderReservations (OrderReservationId, OrderId, ReservationStatus, " +
            "RequestedAtUtc, ExpiresAtUtc, PaymentConfirmedAtUtc, ReleasedAtUtc, ReleaseReason, OperationId) " +
            $"VALUES ('{Guid.NewGuid()}', '{otherOrderId}', 9, '{now:O}', '{now.AddHours(5):O}', NULL, NULL, 9, " +
            $"'{Guid.NewGuid()}')");
        var storedForeignCustomerOrder = await context.Set<BranchOrderProjection>()
            .SingleAsync(x => x.OrderId == otherOrderId);
        Assert.Equal(unknownCustomerId, storedForeignCustomerOrder.CustomerId);
        var storedCentralOnlyStatus = await context.Set<BranchOrderReservationProjection>()
            .SingleAsync(x => x.OrderId == otherOrderId);
        Assert.Equal((byte)9, storedCentralOnlyStatus.ReservationStatus);
        Assert.Equal((byte)9, storedCentralOnlyStatus.ReleaseReason);
    }

    private static BranchOrderLineProjection NewLine(
        Guid lineId,
        Guid orderId,
        string sku,
        decimal quantity,
        decimal unitPrice,
        decimal gross,
        decimal discount,
        decimal net)
    {
        var line = New<BranchOrderLineProjection>();
        Set(line, nameof(BranchOrderLineProjection.OrderLineId), lineId);
        Set(line, nameof(BranchOrderLineProjection.OrderId), orderId);
        Set(line, nameof(BranchOrderLineProjection.ProductId), Guid.NewGuid());
        Set(line, nameof(BranchOrderLineProjection.ProductUnitId), Guid.NewGuid());
        Set(line, nameof(BranchOrderLineProjection.SKU), sku);
        Set(line, nameof(BranchOrderLineProjection.ProductName), sku == "SKU-1" ? "Product One" : "Product Two");
        Set(line, nameof(BranchOrderLineProjection.Quantity), quantity);
        Set(line, nameof(BranchOrderLineProjection.UnitPrice), unitPrice);
        Set(line, nameof(BranchOrderLineProjection.GrossLineAmount), gross);
        Set(line, nameof(BranchOrderLineProjection.DiscountAmount), discount);
        Set(line, nameof(BranchOrderLineProjection.NetLineAmount), net);
        return line;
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
    /// يوفّر لحظة UTC ثابتة لدورة حياة أمر الشراء وحجزه المختبرين.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
