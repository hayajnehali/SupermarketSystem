using Microsoft.Data.SqlClient;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;

/// <summary>
/// قاعدة بيانات معزولة لكل اختبار، مع التحقق من أن الخادم الفعلي هو SQL Server 2025.
/// </summary>
internal sealed class SqlServer2025TestDatabase : IAsyncDisposable
{
    private readonly string _adminConnectionString;

    private SqlServer2025TestDatabase(string databaseName, string adminConnectionString, string connectionString, string productVersion)
    {
        DatabaseName = databaseName;
        _adminConnectionString = adminConnectionString;
        ConnectionString = connectionString;
        ProductVersion = productVersion;
    }

    public string DatabaseName { get; }
    public string ConnectionString { get; }
    public string ProductVersion { get; }

    public static async Task<SqlServer2025TestDatabase> CreateAsync(string databasePrefix)
    {
        var configuredConnectionString = Environment.GetEnvironmentVariable("SUPERMARKET_SQLSERVER_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(configuredConnectionString))
        {
            throw new InvalidOperationException(
                "SUPERMARKET_SQLSERVER_TEST_CONNECTION must point to an isolated SQL Server 2025 test instance.");
        }

        var databaseName = $"{databasePrefix}_{Guid.NewGuid():N}";
        var adminConnectionString = new SqlConnectionStringBuilder(configuredConnectionString)
        {
            InitialCatalog = "master"
        }.ConnectionString;

        await using (var adminConnection = new SqlConnection(adminConnectionString))
        {
            await adminConnection.OpenAsync();
            await using var createDatabase = adminConnection.CreateCommand();
            createDatabase.CommandText = $"CREATE DATABASE [{databaseName}]";
            await createDatabase.ExecuteNonQueryAsync();
        }

        var connectionString = new SqlConnectionStringBuilder(configuredConnectionString)
        {
            InitialCatalog = databaseName
        }.ConnectionString;

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var versionCommand = connection.CreateCommand();
        versionCommand.CommandText = "SELECT CONVERT(nvarchar(128), SERVERPROPERTY('ProductVersion'))";
        var productVersion = (string?)await versionCommand.ExecuteScalarAsync()
            ?? throw new InvalidOperationException("SQL Server did not return ProductVersion.");

        Assert.StartsWith("17.", productVersion);

        return new SqlServer2025TestDatabase(databaseName, adminConnectionString, connectionString, productVersion);
    }

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// تنفيذ استعلام قراءة وإرجاع الصفوف بأسماء الأعمدة، للتحقق من كتالوج SQL Server الفعلي.
    /// </summary>
    public async Task<IReadOnlyList<Dictionary<string, object?>>> QueryAsync(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;

        var rows = new List<Dictionary<string, object?>>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var ordinal = 0; ordinal < reader.FieldCount; ordinal++)
            {
                row[reader.GetName(ordinal)] = reader.IsDBNull(ordinal) ? null : reader.GetValue(ordinal);
            }

            rows.Add(row);
        }

        return rows;
    }

    public async ValueTask DisposeAsync()
    {
        await using var connection = new SqlConnection(_adminConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
            DROP DATABASE [{DatabaseName}];
            """;
        await command.ExecuteNonQueryAsync();
    }
}
