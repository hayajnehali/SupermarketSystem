using Central.Domain.ProductCatalog;
using Central.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace Central.SqlServer.IntegrationTests.ProductCatalog;

public sealed class ProductSkuSqlServerTests
{
    [Fact]
    public async Task Sku_Should_Preserve_Original_Casing_And_Enforce_Case_Insensitive_Uniqueness()
    {
        var configuredConnectionString =
            Environment.GetEnvironmentVariable("SUPERMARKET_SQLSERVER_TEST_CONNECTION");

        Assert.False(
            string.IsNullOrWhiteSpace(configuredConnectionString),
            "SUPERMARKET_SQLSERVER_TEST_CONNECTION must point to an isolated SQL Server test instance.");

        // Always create a uniquely named database. Never delete or reuse a caller-supplied database.
        var databaseName = $"SupermarketSkuTests_{Guid.NewGuid():N}";
        var connectionString = new SqlConnectionStringBuilder(configuredConnectionString)
        {
            InitialCatalog = databaseName
        }.ConnectionString;

        var actor = new TestCurrentActor(Guid.NewGuid());
        var clock = new TestClock();
        var options = new DbContextOptionsBuilder<CentralDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var db = new CentralDbContext(options, actor, clock);

        try
        {
            await db.Database.EnsureCreatedAsync();

            var category = ProductCategory.Create(
                parentCategoryId: null,
                categoryCode: "SKU-TEST",
                name: "SKU Integration Test",
                description: null,
                displayOrder: 0);

            db.ProductCategories.Add(category);

            var product = Product.Create(
                sku: "MiXeD-Sku-01",
                name: "SKU casing test",
                categoryId: category.Id);

            db.Products.Add(product);
            await db.SaveChangesAsync();

            db.ChangeTracker.Clear();

            var storedSku = await db.Products
                .AsNoTracking()
                .Where(x => x.Id == product.Id)
                .Select(x => x.Sku)
                .SingleAsync();

            Assert.Equal("MiXeD-Sku-01", storedSku);

            db.Products.Add(Product.Create(
                sku: "mixed-sku-01",
                name: "Duplicate SKU test",
                categoryId: category.Id));

            var exception = await Assert.ThrowsAsync<DbUpdateException>(
                () => db.SaveChangesAsync());

            var sqlException = Assert.IsType<SqlException>(exception.InnerException);
            Assert.Contains(sqlException.Number, new[] { 2601, 2627 });
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class TestCurrentActor(Guid userId) : ICurrentActor
    {
        public Guid? UserId { get; } = userId;
        public Guid? EmployeeId => null;
        public Guid? BranchId => null;
        public string? DeviceId => "sql-server-integration-test";
        public bool IsAuthenticated => true;
    }

    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
