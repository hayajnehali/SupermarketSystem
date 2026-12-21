using Branch.Infrastructure.Operations.Maintenance.Persistence;
using Branch.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود الأصل القابل للصيانة وطلب الصيانة ومستند الصيانة في الفرع.
/// </summary>
public sealed class BranchMaintenanceSqlServerTests
{
    private static readonly string[] Tables =
    [
        "maintenance.MaintainableAssets",
        "maintenance.MaintenanceRequests",
        "maintenance.MaintenanceDocuments"
    ];

    private static readonly Dictionary<string, string> PrimaryKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["maintenance.MaintainableAssets"] = "PK_MaintainableAssets",
        ["maintenance.MaintenanceRequests"] = "PK_MaintenanceRequests",
        ["maintenance.MaintenanceDocuments"] = "PK_MaintenanceDocuments"
    };

    private static readonly string[] ApprovedChecks =
    [
        "CK_MaintainableAssets_AssetType_Code",
        "CK_MaintainableAssets_AssetStatus_Code",
        "CK_MaintenanceRequests_Urgency_Code",
        "CK_MaintenanceRequests_RequestStatus_Code"
    ];

    private static readonly string[] UniqueIndexes =
    [
        "UX_MaintainableAssets_BranchId_AssetCode"
    ];

    private static readonly string[] AlternateKeys =
    [
        "AK_MaintainableAssets_BranchId_MaintainableAssetId"
    ];

    // EF Core auto-creates supporting indexes for the local relationships.
    private static readonly string[] ForeignKeyConventionIndexes =
    [
        "IX_MaintenanceDocuments_MaintenanceRequestId",
        "IX_MaintenanceRequests_MaintainableAssetId",
        "IX_MaintenanceRequests_BranchId_MaintainableAssetId"
    ];

    private static readonly string[] ForeignKeyPairs =
    [
        "maintenance.MaintenanceRequests>maintenance.MaintainableAssets",
        "maintenance.MaintenanceRequests>maintenance.MaintainableAssets",
        "maintenance.MaintenanceDocuments>maintenance.MaintenanceRequests"
    ];

    [Fact]
    public async Task Approved_Columns_Keys_Checks_Indexes_And_Foreign_Keys_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchMaintenanceContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 19, 0, 0, TimeSpan.Zero));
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
        Assert.Equal(ForeignKeyConventionIndexes.Order(),
            indexes.Where(x => !(bool)x["IsUnique"]!).Select(x => (string)x["Name"]!).Order());

        var foreignKeys = await database.QueryAsync(
            "SELECT fk.name AS Name, " +
            "OBJECT_SCHEMA_NAME(fk.parent_object_id) + '.' + OBJECT_NAME(fk.parent_object_id) AS Dependent, " +
            "OBJECT_SCHEMA_NAME(fk.referenced_object_id) + '.' + OBJECT_NAME(fk.referenced_object_id) AS Principal, " +
            "fk.delete_referential_action_desc AS [Action] FROM sys.foreign_keys AS fk " +
            $"WHERE fk.parent_object_id IN ({tableList})");
        Assert.Equal(ForeignKeyPairs.Order(), foreignKeys
            .Select(x => $"{(string)x["Dependent"]!}>{(string)x["Principal"]!}").Order());
        Assert.All(foreignKeys, fk => Assert.Equal("NO_ACTION", (string)fk["Action"]!));
        Assert.Equal(new[]
        {
            "FK_MaintenanceDocuments_MaintenanceRequests_MaintenanceRequestId",
            "FK_MaintenanceRequests_MaintainableAssets_BranchId_MaintainableAssetId",
            "FK_MaintenanceRequests_MaintainableAssets_MaintainableAssetId"
        }.Order(), foreignKeys.Select(x => (string)x["Name"]!).Order());
    }

    [Fact]
    public async Task Maintenance_Records_Should_Roundtrip_And_Enforce_Approved_Constraints()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchMaintenanceModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 20, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var now = clock.UtcNow.UtcDateTime;
        var branchId = Guid.NewGuid();
        var otherBranchId = Guid.NewGuid();
        var assetId = Guid.NewGuid();
        var requestId = Guid.NewGuid();
        var unregisteredRequestId = Guid.NewGuid();
        var documentId = Guid.NewGuid();
        var hash = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();

        var asset = New<BranchMaintainableAssetProjection>();
        Set(asset, nameof(BranchMaintainableAssetProjection.MaintainableAssetId), assetId);
        Set(asset, nameof(BranchMaintainableAssetProjection.AssetCode), "POS-001");
        Set(asset, nameof(BranchMaintainableAssetProjection.BranchId), branchId);
        Set(asset, nameof(BranchMaintainableAssetProjection.AssetType), (byte)1);
        Set(asset, nameof(BranchMaintainableAssetProjection.Name), "Main POS Terminal");
        Set(asset, nameof(BranchMaintainableAssetProjection.SerialNumber), "SN-12345");
        Set(asset, nameof(BranchMaintainableAssetProjection.LocationDescription), "Cashier desk 1");
        Set(asset, nameof(BranchMaintainableAssetProjection.AssetStatus), (byte)1);
        Set(asset, nameof(BranchMaintainableAssetProjection.RegisteredAtUtc), now);
        context.Set<BranchMaintainableAssetProjection>().Add(asset);

        var request = New<BranchMaintenanceRequestProjection>();
        Set(request, nameof(BranchMaintenanceRequestProjection.MaintenanceRequestId), requestId);
        Set(request, nameof(BranchMaintenanceRequestProjection.RequestNumber), "MNT-001");
        Set(request, nameof(BranchMaintenanceRequestProjection.BranchId), branchId);
        Set(request, nameof(BranchMaintenanceRequestProjection.MaintainableAssetId), assetId);
        Set(request, nameof(BranchMaintenanceRequestProjection.AssetDescription), "POS terminal");
        Set(request, nameof(BranchMaintenanceRequestProjection.LocationDescription), "Cashier desk 1");
        Set(request, nameof(BranchMaintenanceRequestProjection.FaultDescription), "Terminal does not boot.");
        Set(request, nameof(BranchMaintenanceRequestProjection.Urgency), (byte)2);
        Set(request, nameof(BranchMaintenanceRequestProjection.RequestStatus), (byte)1);
        Set(request, nameof(BranchMaintenanceRequestProjection.RequestedByEmployeeId), Guid.NewGuid());
        Set(request, nameof(BranchMaintenanceRequestProjection.RequestedAtUtc), now);
        context.Set<BranchMaintenanceRequestProjection>().Add(request);

        var unregistered = New<BranchMaintenanceRequestProjection>();
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.MaintenanceRequestId), unregisteredRequestId);
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.RequestNumber), "MNT-002");
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.BranchId), branchId);
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.MaintainableAssetId), null);
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.AssetDescription), "Backroom refrigerator");
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.LocationDescription), "Backroom");
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.FaultDescription), "Not cooling.");
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.Urgency), (byte)3);
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.RequestStatus), (byte)1);
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.RequestedByEmployeeId), Guid.NewGuid());
        Set(unregistered, nameof(BranchMaintenanceRequestProjection.RequestedAtUtc), now);
        context.Set<BranchMaintenanceRequestProjection>().Add(unregistered);

        var document = New<BranchMaintenanceDocumentProjection>();
        Set(document, nameof(BranchMaintenanceDocumentProjection.MaintenanceDocumentId), documentId);
        Set(document, nameof(BranchMaintenanceDocumentProjection.MaintenanceRequestId), requestId);
        Set(document, nameof(BranchMaintenanceDocumentProjection.DocumentType), (byte)1);
        Set(document, nameof(BranchMaintenanceDocumentProjection.StorageKey), "maintenance/2026/12/fault.jpg");
        Set(document, nameof(BranchMaintenanceDocumentProjection.OriginalFileName), "fault.jpg");
        Set(document, nameof(BranchMaintenanceDocumentProjection.ContentType), "image/jpeg");
        Set(document, nameof(BranchMaintenanceDocumentProjection.UploadedByUserId), Guid.NewGuid());
        Set(document, nameof(BranchMaintenanceDocumentProjection.UploadedAtUtc), now);
        Set(document, nameof(BranchMaintenanceDocumentProjection.DocumentHash), hash);
        context.Set<BranchMaintenanceDocumentProjection>().Add(document);

        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var storedAsset = await context.Set<BranchMaintainableAssetProjection>()
            .SingleAsync(x => x.MaintainableAssetId == assetId);
        Assert.Equal("POS-001", storedAsset.AssetCode);
        Assert.Equal(branchId, storedAsset.BranchId);
        Assert.Equal((byte)1, storedAsset.AssetType);
        Assert.Equal("Main POS Terminal", storedAsset.Name);
        Assert.Equal("SN-12345", storedAsset.SerialNumber);
        Assert.Equal("Cashier desk 1", storedAsset.LocationDescription);
        Assert.Equal((byte)1, storedAsset.AssetStatus);
        Assert.Equal(now, storedAsset.RegisteredAtUtc);

        var storedRequest = await context.Set<BranchMaintenanceRequestProjection>()
            .SingleAsync(x => x.MaintenanceRequestId == requestId);
        Assert.Equal("MNT-001", storedRequest.RequestNumber);
        Assert.Equal(assetId, storedRequest.MaintainableAssetId);
        Assert.Equal("Cashier desk 1", storedRequest.LocationDescription);
        Assert.Equal("Terminal does not boot.", storedRequest.FaultDescription);
        Assert.Equal((byte)2, storedRequest.Urgency);
        Assert.Equal((byte)1, storedRequest.RequestStatus);
        Assert.Equal(now, storedRequest.RequestedAtUtc);

        var storedUnregistered = await context.Set<BranchMaintenanceRequestProjection>()
            .SingleAsync(x => x.MaintenanceRequestId == unregisteredRequestId);
        Assert.Null(storedUnregistered.MaintainableAssetId);
        Assert.Equal("MNT-002", storedUnregistered.RequestNumber);

        var storedDocument = await context.Set<BranchMaintenanceDocumentProjection>()
            .SingleAsync(x => x.MaintenanceDocumentId == documentId);
        Assert.Equal(requestId, storedDocument.MaintenanceRequestId);
        Assert.Equal((byte)1, storedDocument.DocumentType);
        Assert.Equal("maintenance/2026/12/fault.jpg", storedDocument.StorageKey);
        Assert.Equal("fault.jpg", storedDocument.OriginalFileName);
        Assert.Equal("image/jpeg", storedDocument.ContentType);
        Assert.Equal(hash, storedDocument.DocumentHash);
        Assert.Equal(now, storedDocument.UploadedAtUtc);

        var beforeUpdate = await database.QueryAsync(
            $"SELECT RowVersion AS Value FROM maintenance.MaintainableAssets WHERE MaintainableAssetId = '{assetId}'");
        await database.ExecuteAsync(
            $"UPDATE maintenance.MaintainableAssets SET Name = N'Main POS Terminal 2' WHERE MaintainableAssetId = '{assetId}'");
        var afterUpdate = await database.QueryAsync(
            $"SELECT RowVersion AS Value FROM maintenance.MaintainableAssets WHERE MaintainableAssetId = '{assetId}'");
        Assert.NotEqual((byte[])beforeUpdate[0]["Value"]!, (byte[])afterUpdate[0]["Value"]!);

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE maintenance.MaintainableAssets SET AssetType = 9 WHERE MaintainableAssetId = '{assetId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE maintenance.MaintainableAssets SET AssetStatus = 9 WHERE MaintainableAssetId = '{assetId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE maintenance.MaintenanceRequests SET Urgency = 9 WHERE MaintenanceRequestId = '{requestId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE maintenance.MaintenanceRequests SET RequestStatus = 9 WHERE MaintenanceRequestId = '{requestId}'"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO maintenance.MaintainableAssets (MaintainableAssetId, AssetCode, BranchId, AssetType, " +
            "Name, SerialNumber, LocationDescription, AssetStatus, RegisteredAtUtc) VALUES " +
            $"(NEWID(), N'POS-001', '{branchId}', 1, N'Duplicate', NULL, N'Desk', 1, '{now:O}')"));

        var otherAssetId = Guid.NewGuid();
        await database.ExecuteAsync(
            "INSERT INTO maintenance.MaintainableAssets (MaintainableAssetId, AssetCode, BranchId, AssetType, " +
            "Name, SerialNumber, LocationDescription, AssetStatus, RegisteredAtUtc) VALUES " +
            $"('{otherAssetId}', N'POS-999', '{otherBranchId}', 1, N'Other Branch Asset', NULL, N'Desk', 1, '{now:O}')");

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "INSERT INTO maintenance.MaintenanceRequests (MaintenanceRequestId, RequestNumber, BranchId, " +
            "MaintainableAssetId, AssetDescription, LocationDescription, FaultDescription, Urgency, RequestStatus, " +
            "RequestedByEmployeeId, RequestedAtUtc) VALUES " +
            $"(NEWID(), N'MNT-BAD-1', '{branchId}', '{otherAssetId}', N'Asset', N'Desk', N'Fault', 1, 1, NEWID(), '{now:O}')"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "INSERT INTO maintenance.MaintenanceRequests (MaintenanceRequestId, RequestNumber, BranchId, " +
            "MaintainableAssetId, AssetDescription, LocationDescription, FaultDescription, Urgency, RequestStatus, " +
            "RequestedByEmployeeId, RequestedAtUtc) VALUES " +
            $"(NEWID(), N'MNT-BAD-2', '{branchId}', '{Guid.NewGuid()}', N'Asset', N'Desk', N'Fault', 1, 1, NEWID(), '{now:O}')"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "INSERT INTO maintenance.MaintenanceDocuments (MaintenanceDocumentId, MaintenanceRequestId, DocumentType, " +
            "StorageKey, OriginalFileName, ContentType, UploadedByUserId, UploadedAtUtc, DocumentHash) VALUES " +
            $"(NEWID(), '{Guid.NewGuid()}', 1, N'key', N'file.jpg', N'image/jpeg', NEWID(), '{now:O}', 0x01)"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM maintenance.MaintainableAssets WHERE MaintainableAssetId = '{assetId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM maintenance.MaintenanceRequests WHERE MaintenanceRequestId = '{requestId}'"));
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
    /// يوفّر لحظة UTC ثابتة لدورة حياة سجلات الصيانة المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
