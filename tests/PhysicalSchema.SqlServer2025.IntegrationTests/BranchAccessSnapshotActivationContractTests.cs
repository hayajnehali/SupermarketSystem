using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يختبر عقد نشر لقطة صلاحيات الفرع على SQL Server 2025: التفعيل الذري، التراجع،
/// تسلسل الإصدارات، إعادة ربط الجلسات وإبطال غير الصالح منها.
/// الإجراء المخزن هنا Fixture للاختبار فقط، وليس تنفيذاً لخدمة الإنتاج.
/// </summary>
public sealed class BranchAccessSnapshotActivationContractTests
{
    [Fact]
    public async Task Activation_Rebinds_Eligible_Sessions_And_Revokes_Invalid_Sessions_Without_Extending_Deadlines()
    {
        await using var database = await CreateDatabaseAsync();
        var now = Utc(2030, 1, 1, 12, 0, 0);
        var branchId = Id("b4200000-0000-0000-0000-000000000001");
        var otherBranchId = Id("b4200000-0000-0000-0000-000000000002");
        var oldSnapshotId = Id("b4210000-0000-0000-0000-000000000001");
        var newSnapshot = Request("b4210000-0000-0000-0000-000000000002", 2, "access-v2");

        var employee1 = Id("b4220000-0000-0000-0000-000000000001");
        var employee2 = Id("b4220000-0000-0000-0000-000000000002");
        var device1 = Id("b4230000-0000-0000-0000-000000000001");
        var device2 = Id("b4230000-0000-0000-0000-000000000002");

        await StageSnapshotAsync(
            database,
            Request(oldSnapshotId, 1, "access-v1"),
            new[] { new EmployeeInput(employee1, 1), new EmployeeInput(employee2, 1) },
            new[] { new DeviceInput(device1, 2), new DeviceInput(device2, 2) },
            new[] { new PermissionInput(employee1, branchId, "inventory.read", 1, now.AddDays(-1), null) });
        await ActivateAsync(database, Request(oldSnapshotId, 1, "access-v1"), branchId, now);

        var issuedAt = now.AddHours(-2);
        var validLastActivity = now.AddMinutes(-5);
        var validLastCentralVerification = now.AddHours(-1);
        var validExpiry = now.AddHours(1);

        var validSession = new SessionInput(
            Id("b4240000-0000-0000-0000-000000000001"), employee1, device1, branchId,
            issuedAt, validLastActivity, validLastCentralVerification, validExpiry);
        var permissionRemovedSession = validSession with
        {
            SessionId = Id("b4240000-0000-0000-0000-000000000002")
        };
        var removedEmployeeSession = validSession with
        {
            SessionId = Id("b4240000-0000-0000-0000-000000000003"),
            EmployeeId = employee2
        };
        var disabledDeviceSession = validSession with
        {
            SessionId = Id("b4240000-0000-0000-0000-000000000004"),
            DeviceId = device2
        };
        var expiredSession = validSession with
        {
            SessionId = Id("b4240000-0000-0000-0000-000000000005"),
            ExpiresAtUtc = now.AddMinutes(-1)
        };
        var idleSession = validSession with
        {
            SessionId = Id("b4240000-0000-0000-0000-000000000006"),
            LastActivityAtUtc = now.AddMinutes(-31)
        };
        var wrongBranchSession = validSession with
        {
            SessionId = Id("b4240000-0000-0000-0000-000000000007"),
            BranchId = otherBranchId
        };
        var staleOfflineSession = validSession with
        {
            SessionId = Id("b4240000-0000-0000-0000-000000000008"),
            LastCentralVerifiedAtUtc = now.AddHours(-25)
        };

        foreach (var session in new[]
        {
            validSession,
            permissionRemovedSession,
            removedEmployeeSession,
            disabledDeviceSession,
            expiredSession,
            idleSession,
            wrongBranchSession,
            staleOfflineSession
        })
        {
            await InsertSessionAsync(database, oldSnapshotId, session);
        }

        await StageSnapshotAsync(
            database,
            newSnapshot,
            new[] { new EmployeeInput(employee1, 1) },
            new[]
            {
                new DeviceInput(device1, 2),
                new DeviceInput(device2, 3)
            },
            Array.Empty<PermissionInput>());

        await ActivateAsync(database, newSnapshot, branchId, now);

        var active = await ReadActiveSnapshotAsync(database);
        Assert.Equal(newSnapshot.SnapshotId, active.SnapshotId);
        Assert.Equal(2L, active.SourceVersion);
        Assert.Equal(1, await ActiveSnapshotCountAsync(database));

        foreach (var session in new[] { validSession, permissionRemovedSession })
        {
            var row = await ReadSessionAsync(database, session.SessionId);
            Assert.Equal(newSnapshot.SnapshotId, Assert.IsType<Guid>(row["BranchAccessSnapshotId"]));
            Assert.Null(row["RevokedAtUtc"]);
            Assert.Null(row["RevocationReason"]);
            Assert.Equal(session.IssuedAtUtc, Assert.IsType<DateTime>(row["IssuedAtUtc"]));
            Assert.Equal(session.LastActivityAtUtc, Assert.IsType<DateTime>(row["LastActivityAtUtc"]));
            Assert.Equal(session.LastCentralVerifiedAtUtc, Assert.IsType<DateTime>(row["LastCentralVerifiedAtUtc"]));
            Assert.Equal(session.ExpiresAtUtc, Assert.IsType<DateTime>(row["ExpiresAtUtc"]));
        }

        await AssertRevokedAsync(database, removedEmployeeSession.SessionId, now, "EmployeeNotActiveInSnapshot");
        await AssertRevokedAsync(database, disabledDeviceSession.SessionId, now, "DeviceNotActiveInSnapshot");
        await AssertRevokedAsync(database, expiredSession.SessionId, now, "SessionExpired");
        await AssertRevokedAsync(database, idleSession.SessionId, now, "IdleTimeout");
        await AssertRevokedAsync(database, wrongBranchSession.SessionId, now, "BranchMismatch");
        await AssertRevokedAsync(database, staleOfflineSession.SessionId, now, "OfflineAuthorizationExpired");

        var removedPermission = await database.QueryAsync(
            "SELECT COUNT(*) AS PermissionCount " +
            "FROM org.BranchAccessSnapshotPermissions AS p " +
            "INNER JOIN org.BranchAccessSnapshotEmployees AS e " +
            "ON e.BranchAccessSnapshotEmployeeId = p.BranchAccessSnapshotEmployeeId " +
            "WHERE e.BranchAccessSnapshotId = '" + newSnapshot.SnapshotId.ToString("D") + "' " +
            "AND e.EmployeeId = '" + employee1.ToString("D") + "' " +
            "AND p.PermissionCode = N'inventory.read';");
        Assert.Equal(0, Convert.ToInt32(Assert.Single(removedPermission)["PermissionCount"]));
    }

    [Fact]
    public async Task Failed_Activation_Rolls_Back_The_Header_Children_Active_Pointer_And_Session_Changes()
    {
        await using var database = await CreateDatabaseAsync();
        var now = Utc(2030, 1, 1, 12, 0, 0);
        var branchId = Id("b4300000-0000-0000-0000-000000000001");
        var oldSnapshot = Request("b4310000-0000-0000-0000-000000000001", 1, "rollback-v1");
        var newSnapshot = Request("b4310000-0000-0000-0000-000000000002", 2, "rollback-v2");
        var employeeId = Id("b4320000-0000-0000-0000-000000000001");
        var deviceId = Id("b4330000-0000-0000-0000-000000000001");
        var session = new SessionInput(
            Id("b4340000-0000-0000-0000-000000000001"),
            employeeId,
            deviceId,
            branchId,
            now.AddHours(-2),
            now.AddMinutes(-5),
            now.AddHours(-1),
            now.AddHours(1));

        await StageSnapshotAsync(
            database,
            oldSnapshot,
            new[] { new EmployeeInput(employeeId, 1) },
            new[] { new DeviceInput(deviceId, 2) },
            Array.Empty<PermissionInput>());
        await ActivateAsync(database, oldSnapshot, branchId, now);
        await InsertSessionAsync(database, oldSnapshot.SnapshotId, session);

        await StageSnapshotAsync(
            database,
            newSnapshot,
            new[] { new EmployeeInput(employeeId, 1) },
            new[] { new DeviceInput(deviceId, 2) },
            Array.Empty<PermissionInput>());

        var exception = await Assert.ThrowsAsync<SqlException>(
            () => ActivateAsync(database, newSnapshot, branchId, now, failAfterSessionChanges: true));
        Assert.Equal(51005, exception.Number);

        var afterRollback = await ReadActiveSnapshotAsync(database);
        Assert.Equal(oldSnapshot.SnapshotId, afterRollback.SnapshotId);
        Assert.Equal(1, await ActiveSnapshotCountAsync(database));

        var newHeader = await database.QueryAsync(
            "SELECT COUNT(*) AS SnapshotCount FROM org.BranchAccessSnapshots " +
            "WHERE BranchAccessSnapshotId = '" + newSnapshot.SnapshotId.ToString("D") + "';");
        Assert.Equal(0, Convert.ToInt32(Assert.Single(newHeader)["SnapshotCount"]));

        var sessionAfterRollback = await ReadSessionAsync(database, session.SessionId);
        Assert.Equal(oldSnapshot.SnapshotId, Assert.IsType<Guid>(sessionAfterRollback["BranchAccessSnapshotId"]));
        Assert.Null(sessionAfterRollback["RevokedAtUtc"]);
        Assert.Null(sessionAfterRollback["RevocationReason"]);

        await ActivateAsync(database, newSnapshot, branchId, now);
        Assert.Equal(newSnapshot.SnapshotId, (await ReadActiveSnapshotAsync(database)).SnapshotId);
        Assert.Equal(newSnapshot.SnapshotId,
            Assert.IsType<Guid>((await ReadSessionAsync(database, session.SessionId))["BranchAccessSnapshotId"]));
    }

    [Fact]
    public async Task Concurrent_Activation_Is_Serialized_And_Leaves_The_Highest_Source_Version_Active()
    {
        await using var database = await CreateDatabaseAsync();
        var now = Utc(2030, 1, 1, 12, 0, 0);
        var branchId = Id("b4400000-0000-0000-0000-000000000001");
        var employeeId = Id("b4410000-0000-0000-0000-000000000001");
        var deviceId = Id("b4420000-0000-0000-0000-000000000001");
        var version1 = Request("b4430000-0000-0000-0000-000000000001", 1, "concurrency-v1");
        var version2 = Request("b4430000-0000-0000-0000-000000000002", 2, "concurrency-v2");
        var version3 = Request("b4430000-0000-0000-0000-000000000003", 3, "concurrency-v3");

        await StageSnapshotAsync(
            database,
            version1,
            new[] { new EmployeeInput(employeeId, 1) },
            new[] { new DeviceInput(deviceId, 2) },
            Array.Empty<PermissionInput>());
        await ActivateAsync(database, version1, branchId, now);

        foreach (var request in new[] { version2, version3 })
        {
            await StageSnapshotAsync(
                database,
                request,
                new[] { new EmployeeInput(employeeId, 1) },
                new[] { new DeviceInput(deviceId, 2) },
                Array.Empty<PermissionInput>());
        }

        var outcomes = await Task.WhenAll(
            CaptureSqlErrorAsync(() => ActivateAsync(database, version2, branchId, now)),
            CaptureSqlErrorAsync(() => ActivateAsync(database, version3, branchId, now)));

        Assert.All(outcomes, errorNumber => Assert.True(
            errorNumber is null or 51002,
            "Only a stale lower source version may be rejected after serialized activation."));

        var active = await ReadActiveSnapshotAsync(database);
        Assert.Equal(version3.SnapshotId, active.SnapshotId);
        Assert.Equal(3L, active.SourceVersion);
        Assert.Equal(1, await ActiveSnapshotCountAsync(database));

        // Same source version and same hash is idempotent; a different hash for that version is rejected.
        await ActivateAsync(database, version3, branchId, now);
        var differentHash = Request("b4430000-0000-0000-0000-000000000004", 3, "different-payload");
        var hashException = await Assert.ThrowsAsync<SqlException>(
            () => ActivateAsync(database, differentHash, branchId, now));
        Assert.Equal(51001, hashException.Number);

        var staleException = await Assert.ThrowsAsync<SqlException>(
            () => ActivateAsync(database, version2, branchId, now));
        Assert.Equal(51002, staleException.Number);
        Assert.Equal(1, await ActiveSnapshotCountAsync(database));
    }

    [Fact]
    public async Task Operational_Branch_With_No_Active_Snapshot_Is_Not_Treated_As_Initial_Bootstrap()
    {
        await using var database = await CreateDatabaseAsync();
        var now = Utc(2030, 1, 1, 12, 0, 0);
        var branchId = Id("b4500000-0000-0000-0000-000000000001");
        var employeeId = Id("b4510000-0000-0000-0000-000000000001");
        var deviceId = Id("b4520000-0000-0000-0000-000000000001");
        var first = Request("b4530000-0000-0000-0000-000000000001", 1, "bootstrap-v1");
        var second = Request("b4530000-0000-0000-0000-000000000002", 2, "bootstrap-v2");

        await StageSnapshotAsync(
            database,
            first,
            new[] { new EmployeeInput(employeeId, 1) },
            new[] { new DeviceInput(deviceId, 2) },
            Array.Empty<PermissionInput>());
        await ActivateAsync(database, first, branchId, now);

        await database.ExecuteAsync("UPDATE org.BranchAccessSnapshots SET IsActive = 0 WHERE IsActive = 1;");
        await StageSnapshotAsync(
            database,
            second,
            new[] { new EmployeeInput(employeeId, 1) },
            new[] { new DeviceInput(deviceId, 2) },
            Array.Empty<PermissionInput>());

        var exception = await Assert.ThrowsAsync<SqlException>(
            () => ActivateAsync(database, second, branchId, now));
        Assert.Equal(51009, exception.Number);
        Assert.Equal(0, await ActiveSnapshotCountAsync(database));

        var secondHeader = await database.QueryAsync(
            "SELECT COUNT(*) AS SnapshotCount FROM org.BranchAccessSnapshots " +
            "WHERE BranchAccessSnapshotId = '" + second.SnapshotId.ToString("D") + "';");
        Assert.Equal(0, Convert.ToInt32(Assert.Single(secondHeader)["SnapshotCount"]));
    }

    private static async Task<SqlServer2025TestDatabase> CreateDatabaseAsync()
    {
        var database = await SqlServer2025TestDatabase.CreateAsync("BranchAccessSnapshotActivation");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA org;");
        await database.ExecuteAsync(TablesSql);
        await database.ExecuteAsync(ActivationProcedureSql);
        return database;
    }

    private static async Task StageSnapshotAsync(
        SqlServer2025TestDatabase database,
        SnapshotRequest request,
        IReadOnlyCollection<EmployeeInput> employees,
        IReadOnlyCollection<DeviceInput> devices,
        IReadOnlyCollection<PermissionInput> permissions)
    {
        foreach (var employee in employees)
        {
            await ExecuteParameterizedAsync(database,
                "INSERT INTO org.IncomingSnapshotEmployees (SnapshotId, EmployeeId, EmploymentStatus) " +
                "VALUES (@SnapshotId, @EmployeeId, @EmploymentStatus);",
                new SqlParameter("@SnapshotId", SqlDbType.UniqueIdentifier) { Value = request.SnapshotId },
                new SqlParameter("@EmployeeId", SqlDbType.UniqueIdentifier) { Value = employee.EmployeeId },
                new SqlParameter("@EmploymentStatus", SqlDbType.TinyInt) { Value = employee.EmploymentStatus });
        }

        foreach (var device in devices)
        {
            await ExecuteParameterizedAsync(database,
                "INSERT INTO org.IncomingSnapshotDevices " +
                "(SnapshotId, DeviceId, DeviceCode, DeviceType, DeviceStatus, CredentialThumbprint) " +
                "VALUES (@SnapshotId, @DeviceId, @DeviceCode, @DeviceType, @DeviceStatus, NULL);",
                new SqlParameter("@SnapshotId", SqlDbType.UniqueIdentifier) { Value = request.SnapshotId },
                new SqlParameter("@DeviceId", SqlDbType.UniqueIdentifier) { Value = device.DeviceId },
                new SqlParameter("@DeviceCode", SqlDbType.NVarChar, 50) { Value = "TEST-DEVICE" },
                new SqlParameter("@DeviceType", SqlDbType.TinyInt) { Value = (byte)1 },
                new SqlParameter("@DeviceStatus", SqlDbType.TinyInt) { Value = device.DeviceStatus });
        }

        foreach (var permission in permissions)
        {
            await ExecuteParameterizedAsync(database,
                "INSERT INTO org.IncomingSnapshotPermissions " +
                "(SnapshotId, EmployeeId, BranchId, PermissionCode, Effect, EffectiveFromUtc, EffectiveToUtc) " +
                "VALUES (@SnapshotId, @EmployeeId, @BranchId, @PermissionCode, @Effect, @EffectiveFromUtc, @EffectiveToUtc);",
                new SqlParameter("@SnapshotId", SqlDbType.UniqueIdentifier) { Value = request.SnapshotId },
                new SqlParameter("@EmployeeId", SqlDbType.UniqueIdentifier) { Value = permission.EmployeeId },
                new SqlParameter("@BranchId", SqlDbType.UniqueIdentifier) { Value = permission.BranchId },
                new SqlParameter("@PermissionCode", SqlDbType.NVarChar, 100) { Value = permission.PermissionCode },
                new SqlParameter("@Effect", SqlDbType.TinyInt) { Value = permission.Effect },
                new SqlParameter("@EffectiveFromUtc", SqlDbType.DateTime2) { Value = permission.EffectiveFromUtc },
                new SqlParameter("@EffectiveToUtc", SqlDbType.DateTime2) { Value = (object?)permission.EffectiveToUtc ?? DBNull.Value });
        }
    }

    private static async Task InsertSessionAsync(
        SqlServer2025TestDatabase database,
        Guid snapshotId,
        SessionInput session)
    {
        await ExecuteParameterizedAsync(database,
            """
            INSERT INTO org.BranchEmployeeSessions
                (BranchEmployeeSessionId, EmployeeId, DeviceId, BranchId, BranchAccessSnapshotId,
                 IssuedAtUtc, LastActivityAtUtc, LastCentralVerifiedAtUtc, ExpiresAtUtc,
                 RevokedAtUtc, RevocationReason)
            VALUES
                (@SessionId, @EmployeeId, @DeviceId, @BranchId, @SnapshotId,
                 @IssuedAtUtc, @LastActivityAtUtc, @LastCentralVerifiedAtUtc, @ExpiresAtUtc,
                 NULL, NULL);
            """,
            new SqlParameter("@SessionId", SqlDbType.UniqueIdentifier) { Value = session.SessionId },
            new SqlParameter("@EmployeeId", SqlDbType.UniqueIdentifier) { Value = session.EmployeeId },
            new SqlParameter("@DeviceId", SqlDbType.UniqueIdentifier) { Value = session.DeviceId },
            new SqlParameter("@BranchId", SqlDbType.UniqueIdentifier) { Value = session.BranchId },
            new SqlParameter("@SnapshotId", SqlDbType.UniqueIdentifier) { Value = snapshotId },
            new SqlParameter("@IssuedAtUtc", SqlDbType.DateTime2) { Value = session.IssuedAtUtc },
            new SqlParameter("@LastActivityAtUtc", SqlDbType.DateTime2) { Value = session.LastActivityAtUtc },
            new SqlParameter("@LastCentralVerifiedAtUtc", SqlDbType.DateTime2) { Value = session.LastCentralVerifiedAtUtc },
            new SqlParameter("@ExpiresAtUtc", SqlDbType.DateTime2) { Value = session.ExpiresAtUtc });
    }

    private static async Task ActivateAsync(
        SqlServer2025TestDatabase database,
        SnapshotRequest request,
        Guid branchId,
        DateTime nowUtc,
        bool failAfterSessionChanges = false)
    {
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "org.ActivateBranchAccessSnapshot";
        command.Parameters.Add(new SqlParameter("@SnapshotId", SqlDbType.UniqueIdentifier) { Value = request.SnapshotId });
        command.Parameters.Add(new SqlParameter("@SourceVersion", SqlDbType.BigInt) { Value = request.SourceVersion });
        command.Parameters.Add(new SqlParameter("@GeneratedAtUtc", SqlDbType.DateTime2) { Value = nowUtc.AddHours(-2) });
        command.Parameters.Add(new SqlParameter("@LastCentralVerifiedAtUtc", SqlDbType.DateTime2) { Value = nowUtc.AddHours(-1) });
        command.Parameters.Add(new SqlParameter("@AppliedAtUtc", SqlDbType.DateTime2) { Value = nowUtc });
        command.Parameters.Add(new SqlParameter("@ValidUntilUtc", SqlDbType.DateTime2) { Value = nowUtc.AddHours(23) });
        command.Parameters.Add(new SqlParameter("@PayloadHash", SqlDbType.Binary, 32) { Value = request.PayloadHash });
        command.Parameters.Add(new SqlParameter("@BranchId", SqlDbType.UniqueIdentifier) { Value = branchId });
        command.Parameters.Add(new SqlParameter("@NowUtc", SqlDbType.DateTime2) { Value = nowUtc });
        command.Parameters.Add(new SqlParameter("@FailAfterSessionChanges", SqlDbType.Bit) { Value = failAfterSessionChanges });
        await command.ExecuteNonQueryAsync();
    }

    private static async Task ExecuteParameterizedAsync(
        SqlServer2025TestDatabase database,
        string sql,
        params SqlParameter[] parameters)
    {
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<int?> CaptureSqlErrorAsync(Func<Task> action)
    {
        try
        {
            await action();
            return null;
        }
        catch (SqlException exception)
        {
            return exception.Number;
        }
    }

    private static async Task AssertRevokedAsync(
        SqlServer2025TestDatabase database,
        Guid sessionId,
        DateTime revokedAtUtc,
        string reason)
    {
        var row = await ReadSessionAsync(database, sessionId);
        Assert.Equal(revokedAtUtc, Assert.IsType<DateTime>(row["RevokedAtUtc"]));
        Assert.Equal(reason, row["RevocationReason"]?.ToString());
    }

    private static async Task<Dictionary<string, object?>> ReadSessionAsync(
        SqlServer2025TestDatabase database,
        Guid sessionId)
    {
        var rows = await database.QueryAsync(
            "SELECT BranchAccessSnapshotId, IssuedAtUtc, LastActivityAtUtc, LastCentralVerifiedAtUtc, " +
            "ExpiresAtUtc, RevokedAtUtc, RevocationReason " +
            "FROM org.BranchEmployeeSessions WHERE BranchEmployeeSessionId = '" + sessionId.ToString("D") + "';");
        return Assert.Single(rows);
    }

    private static async Task<(Guid SnapshotId, long SourceVersion)> ReadActiveSnapshotAsync(
        SqlServer2025TestDatabase database)
    {
        var rows = await database.QueryAsync(
            "SELECT BranchAccessSnapshotId, SourceVersion FROM org.BranchAccessSnapshots WHERE IsActive = 1;");
        var row = Assert.Single(rows);
        return (
            Assert.IsType<Guid>(row["BranchAccessSnapshotId"]),
            Convert.ToInt64(row["SourceVersion"], System.Globalization.CultureInfo.InvariantCulture));
    }

    private static async Task<int> ActiveSnapshotCountAsync(SqlServer2025TestDatabase database)
    {
        var rows = await database.QueryAsync(
            "SELECT COUNT(*) AS ActiveCount FROM org.BranchAccessSnapshots WHERE IsActive = 1;");
        return Convert.ToInt32(Assert.Single(rows)["ActiveCount"], System.Globalization.CultureInfo.InvariantCulture);
    }

    private static SnapshotRequest Request(string snapshotId, long sourceVersion, string payload)
        => new(Id(snapshotId), sourceVersion, SHA256.HashData(Encoding.UTF8.GetBytes(payload)));

    private static SnapshotRequest Request(Guid snapshotId, long sourceVersion, string payload)
        => new(snapshotId, sourceVersion, SHA256.HashData(Encoding.UTF8.GetBytes(payload)));

    private static Guid Id(string value) => Guid.Parse(value);

    private static DateTime Utc(int year, int month, int day, int hour, int minute, int second)
        => new(year, month, day, hour, minute, second, DateTimeKind.Utc);

    private sealed record SnapshotRequest(Guid SnapshotId, long SourceVersion, byte[] PayloadHash);
    private sealed record EmployeeInput(Guid EmployeeId, byte EmploymentStatus);
    private sealed record DeviceInput(Guid DeviceId, byte DeviceStatus);
    private sealed record PermissionInput(
        Guid EmployeeId,
        Guid BranchId,
        string PermissionCode,
        byte Effect,
        DateTime EffectiveFromUtc,
        DateTime? EffectiveToUtc);
    private sealed record SessionInput(
        Guid SessionId,
        Guid EmployeeId,
        Guid DeviceId,
        Guid BranchId,
        DateTime IssuedAtUtc,
        DateTime LastActivityAtUtc,
        DateTime LastCentralVerifiedAtUtc,
        DateTime ExpiresAtUtc);

    private const string TablesSql = """
        CREATE TABLE org.BranchAccessSnapshots
        (
            BranchAccessSnapshotId uniqueidentifier NOT NULL
                CONSTRAINT PK_BranchAccessSnapshots PRIMARY KEY,
            SourceVersion bigint NOT NULL
                CONSTRAINT UQ_BranchAccessSnapshots_SourceVersion UNIQUE,
            GeneratedAtUtc datetime2(3) NOT NULL,
            LastCentralVerifiedAtUtc datetime2(3) NOT NULL,
            AppliedAtUtc datetime2(3) NOT NULL,
            ValidUntilUtc datetime2(3) NOT NULL,
            PayloadHash binary(32) NOT NULL,
            IsActive bit NOT NULL,
            RowVersion rowversion NOT NULL
        );

        CREATE UNIQUE INDEX UX_BranchAccessSnapshots_Active
            ON org.BranchAccessSnapshots (IsActive)
            WHERE IsActive = 1;

        CREATE TABLE org.BranchAccessSnapshotEmployees
        (
            BranchAccessSnapshotEmployeeId uniqueidentifier NOT NULL
                CONSTRAINT PK_BranchAccessSnapshotEmployees PRIMARY KEY,
            BranchAccessSnapshotId uniqueidentifier NOT NULL,
            EmployeeId uniqueidentifier NOT NULL,
            EmploymentStatus tinyint NOT NULL
                CONSTRAINT CK_BranchAccessSnapshotEmployees_EmploymentStatus_Code CHECK (EmploymentStatus IN (1,2,3)),
            SnapshotEffectiveAtUtc datetime2(3) NOT NULL,
            CONSTRAINT UQ_BranchAccessSnapshotEmployees_Snapshot_Employee
                UNIQUE (BranchAccessSnapshotId, EmployeeId),
            CONSTRAINT FK_BranchAccessSnapshotEmployees_Snapshots
                FOREIGN KEY (BranchAccessSnapshotId)
                REFERENCES org.BranchAccessSnapshots (BranchAccessSnapshotId)
                ON DELETE NO ACTION
        );

        CREATE TABLE org.BranchAccessSnapshotDevices
        (
            BranchAccessSnapshotDeviceId uniqueidentifier NOT NULL
                CONSTRAINT PK_BranchAccessSnapshotDevices PRIMARY KEY,
            BranchAccessSnapshotId uniqueidentifier NOT NULL,
            DeviceId uniqueidentifier NOT NULL,
            DeviceCode nvarchar(50) NOT NULL,
            DeviceType tinyint NOT NULL
                CONSTRAINT CK_BranchAccessSnapshotDevices_DeviceType_Code CHECK (DeviceType IN (1,2,3,4,5)),
            DeviceStatus tinyint NOT NULL
                CONSTRAINT CK_BranchAccessSnapshotDevices_DeviceStatus_Code CHECK (DeviceStatus IN (1,2,3,4)),
            CredentialThumbprint nvarchar(128) NULL,
            SnapshotEffectiveAtUtc datetime2(3) NOT NULL,
            CONSTRAINT UQ_BranchAccessSnapshotDevices_Snapshot_Device
                UNIQUE (BranchAccessSnapshotId, DeviceId),
            CONSTRAINT FK_BranchAccessSnapshotDevices_Snapshots
                FOREIGN KEY (BranchAccessSnapshotId)
                REFERENCES org.BranchAccessSnapshots (BranchAccessSnapshotId)
                ON DELETE NO ACTION
        );

        CREATE TABLE org.BranchAccessSnapshotPermissions
        (
            BranchAccessSnapshotPermissionId uniqueidentifier NOT NULL
                CONSTRAINT PK_BranchAccessSnapshotPermissions PRIMARY KEY,
            BranchAccessSnapshotEmployeeId uniqueidentifier NOT NULL,
            BranchId uniqueidentifier NOT NULL,
            PermissionCode nvarchar(100) NOT NULL,
            Effect tinyint NOT NULL
                CONSTRAINT CK_BranchAccessSnapshotPermissions_Effect_Code CHECK (Effect IN (1,2)),
            EffectiveFromUtc datetime2(3) NOT NULL,
            EffectiveToUtc datetime2(3) NULL,
            CONSTRAINT UQ_BranchAccessSnapshotPermissions_Employee_Permission
                UNIQUE (BranchAccessSnapshotEmployeeId, PermissionCode),
            CONSTRAINT FK_BranchAccessSnapshotPermissions_Employees
                FOREIGN KEY (BranchAccessSnapshotEmployeeId)
                REFERENCES org.BranchAccessSnapshotEmployees (BranchAccessSnapshotEmployeeId)
                ON DELETE NO ACTION
        );

        CREATE TABLE org.BranchEmployeeSessions
        (
            BranchEmployeeSessionId uniqueidentifier NOT NULL
                CONSTRAINT PK_BranchEmployeeSessions PRIMARY KEY,
            EmployeeId uniqueidentifier NOT NULL,
            DeviceId uniqueidentifier NOT NULL,
            BranchId uniqueidentifier NOT NULL,
            BranchAccessSnapshotId uniqueidentifier NOT NULL,
            IssuedAtUtc datetime2(3) NOT NULL,
            LastActivityAtUtc datetime2(3) NOT NULL,
            LastCentralVerifiedAtUtc datetime2(3) NOT NULL,
            ExpiresAtUtc datetime2(3) NOT NULL,
            RevokedAtUtc datetime2(3) NULL,
            RevocationReason nvarchar(300) NULL,
            RowVersion rowversion NOT NULL,
            CONSTRAINT FK_BranchEmployeeSessions_Snapshots
                FOREIGN KEY (BranchAccessSnapshotId)
                REFERENCES org.BranchAccessSnapshots (BranchAccessSnapshotId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_BranchEmployeeSessions_SnapshotEmployees
                FOREIGN KEY (BranchAccessSnapshotId, EmployeeId)
                REFERENCES org.BranchAccessSnapshotEmployees (BranchAccessSnapshotId, EmployeeId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_BranchEmployeeSessions_SnapshotDevices
                FOREIGN KEY (BranchAccessSnapshotId, DeviceId)
                REFERENCES org.BranchAccessSnapshotDevices (BranchAccessSnapshotId, DeviceId)
                ON DELETE NO ACTION
        );

        CREATE TABLE org.IncomingSnapshotEmployees
        (
            SnapshotId uniqueidentifier NOT NULL,
            EmployeeId uniqueidentifier NOT NULL,
            EmploymentStatus tinyint NOT NULL,
            CONSTRAINT PK_IncomingSnapshotEmployees PRIMARY KEY (SnapshotId, EmployeeId)
        );

        CREATE TABLE org.IncomingSnapshotDevices
        (
            SnapshotId uniqueidentifier NOT NULL,
            DeviceId uniqueidentifier NOT NULL,
            DeviceCode nvarchar(50) NOT NULL,
            DeviceType tinyint NOT NULL,
            DeviceStatus tinyint NOT NULL,
            CredentialThumbprint nvarchar(128) NULL,
            CONSTRAINT PK_IncomingSnapshotDevices PRIMARY KEY (SnapshotId, DeviceId)
        );

        CREATE TABLE org.IncomingSnapshotPermissions
        (
            SnapshotId uniqueidentifier NOT NULL,
            EmployeeId uniqueidentifier NOT NULL,
            BranchId uniqueidentifier NOT NULL,
            PermissionCode nvarchar(100) NOT NULL,
            Effect tinyint NOT NULL,
            EffectiveFromUtc datetime2(3) NOT NULL,
            EffectiveToUtc datetime2(3) NULL,
            CONSTRAINT PK_IncomingSnapshotPermissions PRIMARY KEY (SnapshotId, EmployeeId, PermissionCode)
        );
        """;

    private const string ActivationProcedureSql = """
        CREATE OR ALTER PROCEDURE org.ActivateBranchAccessSnapshot
            @SnapshotId uniqueidentifier,
            @SourceVersion bigint,
            @GeneratedAtUtc datetime2(3),
            @LastCentralVerifiedAtUtc datetime2(3),
            @AppliedAtUtc datetime2(3),
            @ValidUntilUtc datetime2(3),
            @PayloadHash binary(32),
            @BranchId uniqueidentifier,
            @NowUtc datetime2(3),
            @FailAfterSessionChanges bit = 0
        AS
        BEGIN
            SET NOCOUNT ON;
            SET XACT_ABORT ON;

            BEGIN TRY
                BEGIN TRANSACTION;

                DECLARE @LockResult int;
                EXEC @LockResult = sys.sp_getapplock
                    @Resource = N'BranchAccessSnapshotPublication',
                    @LockMode = N'Exclusive',
                    @LockOwner = N'Transaction',
                    @LockTimeout = 10000;

                IF @LockResult < 0
                    THROW 51000, 'Could not acquire snapshot publication lock.', 1;

                DECLARE @CurrentSnapshotId uniqueidentifier;
                DECLARE @CurrentSourceVersion bigint;
                DECLARE @CurrentPayloadHash binary(32);
                DECLARE @LatestSourceVersion bigint;

                SELECT @LatestSourceVersion = MAX(SourceVersion)
                FROM org.BranchAccessSnapshots WITH (UPDLOCK, HOLDLOCK);

                SELECT
                    @CurrentSnapshotId = BranchAccessSnapshotId,
                    @CurrentSourceVersion = SourceVersion,
                    @CurrentPayloadHash = PayloadHash
                FROM org.BranchAccessSnapshots WITH (UPDLOCK, HOLDLOCK)
                WHERE IsActive = 1;

                IF @CurrentSnapshotId IS NULL AND @LatestSourceVersion IS NOT NULL
                    THROW 51009, 'An operational Branch cannot return to the bootstrap zero-active state.', 1;

                IF @CurrentSnapshotId IS NOT NULL AND @CurrentSourceVersion <> @LatestSourceVersion
                    THROW 51010, 'The active snapshot is not the latest published source version.', 1;

                IF @CurrentSourceVersion = @SourceVersion
                BEGIN
                    IF @CurrentPayloadHash <> @PayloadHash
                        THROW 51001, 'The same SourceVersion was received with a different payload hash.', 1;

                    COMMIT TRANSACTION;
                    RETURN;
                END;

                IF @LatestSourceVersion IS NOT NULL AND @SourceVersion <= @LatestSourceVersion
                    THROW 51002, 'Snapshot SourceVersion is stale.', 1;

                IF @SourceVersion <= 0
                    THROW 51003, 'Snapshot SourceVersion must be positive.', 1;

                IF @LastCentralVerifiedAtUtc > @NowUtc
                    THROW 51004, 'Central verification time cannot be in the future.', 1;

                IF @ValidUntilUtc <= @NowUtc
                   OR @ValidUntilUtc > DATEADD(HOUR, 24, @LastCentralVerifiedAtUtc)
                    THROW 51004, 'Snapshot validity exceeds the approved Offline window.', 1;

                INSERT INTO org.BranchAccessSnapshots
                    (BranchAccessSnapshotId, SourceVersion, GeneratedAtUtc, LastCentralVerifiedAtUtc,
                     AppliedAtUtc, ValidUntilUtc, PayloadHash, IsActive)
                VALUES
                    (@SnapshotId, @SourceVersion, @GeneratedAtUtc, @LastCentralVerifiedAtUtc,
                     @AppliedAtUtc, @ValidUntilUtc, @PayloadHash, 0);

                INSERT INTO org.BranchAccessSnapshotEmployees
                    (BranchAccessSnapshotEmployeeId, BranchAccessSnapshotId, EmployeeId,
                     EmploymentStatus, SnapshotEffectiveAtUtc)
                SELECT NEWID(), @SnapshotId, EmployeeId, EmploymentStatus, @AppliedAtUtc
                FROM org.IncomingSnapshotEmployees
                WHERE SnapshotId = @SnapshotId;

                INSERT INTO org.BranchAccessSnapshotDevices
                    (BranchAccessSnapshotDeviceId, BranchAccessSnapshotId, DeviceId, DeviceCode,
                     DeviceType, DeviceStatus, CredentialThumbprint, SnapshotEffectiveAtUtc)
                SELECT NEWID(), @SnapshotId, DeviceId, DeviceCode, DeviceType, DeviceStatus,
                       CredentialThumbprint, @AppliedAtUtc
                FROM org.IncomingSnapshotDevices
                WHERE SnapshotId = @SnapshotId;

                IF EXISTS
                (
                    SELECT 1
                    FROM org.IncomingSnapshotPermissions AS p
                    WHERE p.SnapshotId = @SnapshotId
                      AND (p.BranchId <> @BranchId OR NOT EXISTS
                      (
                          SELECT 1
                          FROM org.BranchAccessSnapshotEmployees AS e
                          WHERE e.BranchAccessSnapshotId = @SnapshotId
                            AND e.EmployeeId = p.EmployeeId
                      ))
                )
                    THROW 51004, 'Snapshot permission references an invalid Branch or employee.', 1;

                INSERT INTO org.BranchAccessSnapshotPermissions
                    (BranchAccessSnapshotPermissionId, BranchAccessSnapshotEmployeeId, BranchId,
                     PermissionCode, Effect, EffectiveFromUtc, EffectiveToUtc)
                SELECT NEWID(), e.BranchAccessSnapshotEmployeeId, p.BranchId,
                       p.PermissionCode, p.Effect, p.EffectiveFromUtc, p.EffectiveToUtc
                FROM org.IncomingSnapshotPermissions AS p
                INNER JOIN org.BranchAccessSnapshotEmployees AS e
                    ON e.BranchAccessSnapshotId = @SnapshotId
                   AND e.EmployeeId = p.EmployeeId
                WHERE p.SnapshotId = @SnapshotId;

                IF (SELECT COUNT(*) FROM org.IncomingSnapshotEmployees WHERE SnapshotId = @SnapshotId)
                   <> (SELECT COUNT(*) FROM org.BranchAccessSnapshotEmployees WHERE BranchAccessSnapshotId = @SnapshotId)
                    THROW 51008, 'Persisted employee snapshot count does not match the incoming snapshot.', 1;

                IF (SELECT COUNT(*) FROM org.IncomingSnapshotDevices WHERE SnapshotId = @SnapshotId)
                   <> (SELECT COUNT(*) FROM org.BranchAccessSnapshotDevices WHERE BranchAccessSnapshotId = @SnapshotId)
                    THROW 51008, 'Persisted device snapshot count does not match the incoming snapshot.', 1;

                IF (SELECT COUNT(*) FROM org.IncomingSnapshotPermissions WHERE SnapshotId = @SnapshotId)
                   <> (SELECT COUNT(*)
                       FROM org.BranchAccessSnapshotPermissions AS p
                       INNER JOIN org.BranchAccessSnapshotEmployees AS e
                           ON e.BranchAccessSnapshotEmployeeId = p.BranchAccessSnapshotEmployeeId
                       WHERE e.BranchAccessSnapshotId = @SnapshotId)
                    THROW 51008, 'Persisted permission snapshot count does not match the incoming snapshot.', 1;

                IF @CurrentSnapshotId IS NOT NULL
                BEGIN
                    UPDATE s
                    SET BranchAccessSnapshotId = @SnapshotId
                    FROM org.BranchEmployeeSessions AS s
                    WHERE s.BranchAccessSnapshotId = @CurrentSnapshotId
                      AND s.RevokedAtUtc IS NULL
                      AND s.BranchId = @BranchId
                      AND s.ExpiresAtUtc > @NowUtc
                      AND s.ExpiresAtUtc <= DATEADD(HOUR, 24, s.LastCentralVerifiedAtUtc)
                      AND s.LastActivityAtUtc > DATEADD(MINUTE, -30, @NowUtc)
                      AND s.LastCentralVerifiedAtUtc > DATEADD(HOUR, -24, @NowUtc)
                      AND EXISTS
                      (
                          SELECT 1
                          FROM org.BranchAccessSnapshotEmployees AS e
                          WHERE e.BranchAccessSnapshotId = @SnapshotId
                            AND e.EmployeeId = s.EmployeeId
                            AND e.EmploymentStatus = 1
                      )
                      AND EXISTS
                      (
                          SELECT 1
                          FROM org.BranchAccessSnapshotDevices AS d
                          WHERE d.BranchAccessSnapshotId = @SnapshotId
                            AND d.DeviceId = s.DeviceId
                            AND d.DeviceStatus = 2
                      );

                    UPDATE s
                    SET RevokedAtUtc = @NowUtc,
                        RevocationReason =
                            CASE
                                WHEN s.BranchId <> @BranchId THEN N'BranchMismatch'
                                WHEN s.ExpiresAtUtc <= @NowUtc THEN N'SessionExpired'
                                WHEN s.LastCentralVerifiedAtUtc <= DATEADD(HOUR, -24, @NowUtc)
                                    THEN N'OfflineAuthorizationExpired'
                                WHEN s.ExpiresAtUtc > DATEADD(HOUR, 24, s.LastCentralVerifiedAtUtc)
                                    THEN N'OfflineDeadlineExceeded'
                                WHEN s.LastActivityAtUtc <= DATEADD(MINUTE, -30, @NowUtc) THEN N'IdleTimeout'
                                WHEN NOT EXISTS
                                (
                                    SELECT 1
                                    FROM org.BranchAccessSnapshotEmployees AS e
                                    WHERE e.BranchAccessSnapshotId = @SnapshotId
                                      AND e.EmployeeId = s.EmployeeId
                                      AND e.EmploymentStatus = 1
                                ) THEN N'EmployeeNotActiveInSnapshot'
                                WHEN NOT EXISTS
                                (
                                    SELECT 1
                                    FROM org.BranchAccessSnapshotDevices AS d
                                    WHERE d.BranchAccessSnapshotId = @SnapshotId
                                      AND d.DeviceId = s.DeviceId
                                      AND d.DeviceStatus = 2
                                ) THEN N'DeviceNotActiveInSnapshot'
                                ELSE N'SnapshotRevalidationFailed'
                            END
                    FROM org.BranchEmployeeSessions AS s
                    WHERE s.BranchAccessSnapshotId = @CurrentSnapshotId
                      AND s.RevokedAtUtc IS NULL;
                END;

                UPDATE org.BranchAccessSnapshots
                SET IsActive = 0
                WHERE IsActive = 1;

                IF @FailAfterSessionChanges = 1
                    THROW 51005, 'Injected failure after snapshot and session changes.', 1;

                UPDATE org.BranchAccessSnapshots
                SET IsActive = 1
                WHERE BranchAccessSnapshotId = @SnapshotId;

                IF @@ROWCOUNT <> 1
                    THROW 51006, 'The new snapshot could not be activated.', 1;

                IF (SELECT COUNT(*) FROM org.BranchAccessSnapshots WHERE IsActive = 1) <> 1
                    THROW 51007, 'Exactly one active snapshot is required after activation.', 1;

                DELETE FROM org.IncomingSnapshotEmployees WHERE SnapshotId = @SnapshotId;
                DELETE FROM org.IncomingSnapshotDevices WHERE SnapshotId = @SnapshotId;
                DELETE FROM org.IncomingSnapshotPermissions WHERE SnapshotId = @SnapshotId;

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF XACT_STATE() <> 0
                    ROLLBACK TRANSACTION;
                THROW;
            END CATCH;
        END;
        """;
}
