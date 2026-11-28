using Central.Domain.ProductCatalog;
using Central.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Domain.Shared.ValueObjects;
using Xunit;

namespace Central.SqlServer.IntegrationTests.ProductCatalog;

/// <summary>
/// تتحقق على SQL Server من الاحتفاظ بحالة أحرف SKU الأصلية وفرض التفرد دون حساسية لحالة الأحرف.
/// </summary>
public sealed class ProductSkuSqlServerTests
{
    [Fact]
    public async Task Sku_Should_Preserve_Original_Casing_And_Enforce_Case_Insensitive_Uniqueness()
    {
        var configuredConnectionString = Environment.GetEnvironmentVariable("SUPERMARKET_SQLSERVER_TEST_CONNECTION");
        Assert.False(string.IsNullOrWhiteSpace(configuredConnectionString),
            "SUPERMARKET_SQLSERVER_TEST_CONNECTION must point to an isolated SQL Server test instance.");

        var databaseName = $"SupermarketSkuTests_{Guid.NewGuid():N}";
        var connectionString = new SqlConnectionStringBuilder(configuredConnectionString) { InitialCatalog = databaseName }.ConnectionString;
        var actor = new TestCurrentActor(Guid.NewGuid());
        var clock = new TestClock();
        var options = new DbContextOptionsBuilder<CentralDbContext>().UseSqlServer(connectionString).Options;
        await using var db = new CentralDbContext(options, actor, clock);

        try
        {
            await db.Database.EnsureCreatedAsync();
            var category = ProductCategory.Create(null, "SKU-TEST", L("اختبار تكامل SKU", "SKU Integration Test"), null, 0);
            db.ProductCategories.Add(category);
            var product = Product.Create("MiXeD-Sku-01", L("اختبار حالة SKU", "SKU casing test"), category.Id);
            db.Products.Add(product);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var storedSku = await db.Products.AsNoTracking().Where(x => x.Id == product.Id).Select(x => x.Sku).SingleAsync();
            Assert.Equal("MiXeD-Sku-01", storedSku);

            db.Products.Add(Product.Create("mixed-sku-01", L("اختبار مكرر", "Duplicate SKU test"), category.Id));
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            var sqlException = Assert.IsType<SqlException>(exception.InnerException);
            Assert.Contains(sqlException.Number, new[] { 2601, 2627 });
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    private static LocalizedString L(string ar, string en) => new(ar, en);

/// <summary>
/// يوفر هوية مستخدم تجريبية يحتاجها CentralDbContext أثناء اختبار تكامل SKU.
/// </summary>
    private sealed class TestCurrentActor(Guid userId) : ICurrentActor
    {
        public Guid? UserId { get; } = userId;
        public Guid? EmployeeId => null;
        public Guid? BranchId => null;
        public string? DeviceId => "sql-server-integration-test";
        public bool IsAuthenticated => true;
    }

/// <summary>
/// يوفر الوقت الحالي بتوقيت UTC لاستخدامه في اختبار تكامل SKU.
/// </summary>
    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}