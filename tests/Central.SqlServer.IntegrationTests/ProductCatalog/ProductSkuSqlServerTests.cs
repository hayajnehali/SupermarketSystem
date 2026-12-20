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
/// اختبارات تكامل على SQL Server تتحقق من حفظ SKU بحالة الأحرف الأصلية وفرض عدم التكرار دون حساسية لحالة الأحرف على مستوى قاعدة البيانات.
/// </summary>
public sealed class ProductSkuSqlServerTests
{
    [Fact]
    public async Task Product_Availability_And_Request_Should_Roundtrip()
    {
        var connection = Environment.GetEnvironmentVariable("SUPERMARKET_SQLSERVER_TEST_CONNECTION");
        Assert.False(string.IsNullOrWhiteSpace(connection));
        var isolated = new SqlConnectionStringBuilder(connection) { InitialCatalog = $"SupermarketRequestTests_{Guid.NewGuid():N}" }.ConnectionString;
        var actor = new TestCurrentActor(Guid.NewGuid());
        var options = new DbContextOptionsBuilder<CentralDbContext>().UseSqlServer(isolated).Options;
        await using var db = new CentralDbContext(options, actor, new TestClock());
        try
        {
            await db.Database.EnsureCreatedAsync();
            var category = ProductCategory.Create(null, "REQ-CAT", L("تصنيف", "Category"), null, 0);
            var product = Product.Create("REQ-SKU", L("منتج", "Product"), category.Id);
            var now = DateTime.UtcNow;
            var branch = Guid.NewGuid();
            product.ScheduleBranchAvailability(branch, ProductBranchAvailabilityStatus.Permitted, now, null, now, actor.UserId!.Value);
            var request = ProductRequest.Receive(branch, Guid.NewGuid(), now);
            request.AddReceivedLine("PROPOSED", "منتج", "Product", categoryId: category.Id);
            request.MarkReceivedAtCentral(now);
            request.Decide(ProductRequestDecisionType.Approve, "Accepted", actor.UserId.Value, now);
            db.ProductCategories.Add(category);
            db.Products.Add(product);
            db.Set<ProductRequest>().Add(request);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            var storedProduct = await db.Products.Include("_branchAvailability").SingleAsync(x => x.Id == product.Id);
            Assert.Equal(branch, Assert.Single(storedProduct.GetBranchAvailability()).BranchId);
            var storedRequest = await db.Set<ProductRequest>().Include(x => x.Lines).Include(x => x.Decisions).SingleAsync(x => x.Id == request.Id);
            Assert.Equal(ProductRequestStatus.Approved, storedRequest.Status);
            Assert.Equal("PROPOSED", Assert.Single(storedRequest.Lines).ProposedSku);
            Assert.Equal(ProductRequestDecisionType.Approve, Assert.Single(storedRequest.Decisions).Decision);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [Fact]
    public async Task Product_Composition_And_Media_Should_Roundtrip()
    {
        var configuredConnectionString = Environment.GetEnvironmentVariable("SUPERMARKET_SQLSERVER_TEST_CONNECTION");
        Assert.False(string.IsNullOrWhiteSpace(configuredConnectionString));
        var databaseName = $"SupermarketCatalogTests_{Guid.NewGuid():N}";
        var connectionString = new SqlConnectionStringBuilder(configuredConnectionString) { InitialCatalog = databaseName }.ConnectionString;
        var options = new DbContextOptionsBuilder<CentralDbContext>().UseSqlServer(connectionString).Options;
        await using var db = new CentralDbContext(options, new TestCurrentActor(Guid.NewGuid()), new TestClock());
        try
        {
            await db.Database.EnsureCreatedAsync();
            var category = ProductCategory.Create(null, "CAT-ROUNDTRIP", L("تصنيف", "Category"), null, 0);
            var product = Product.Create("ROUNDTRIP", L("منتج", "Product"), category.Id);
            product.AddUnit("EA", L("قطعة", "Piece"), ProductUnitKind.Piece, true, true, false, false, 0);
            product.AddUnit("BOX", L("صندوق", "Box"), ProductUnitKind.Package, false, true, false, false, 0);
            var units = product.Units.ToArray();
            product.AddBarcode("ABC-001", ProductBarcodeType.Code128, units[0].Id, true);
            product.AddUnitConversion(units[1].Id, units[0].Id, 12m, DateTime.UtcNow.AddDays(-1));
            var hash = Enumerable.Range(0, 32).Select(x => (byte)x).ToArray();
            product.AddMedia("catalog/product/image", ProductMediaType.Image, "image/png", 100, hash, null, L("صورة", "Image"), 0, true);
            var definitions = Enum.GetValues<ProductAttributeValueType>().Select(type =>
                ProductAttributeDefinition.Create(type.ToString(), L("خاصية", "Attribute"), type)).ToArray();
            var values = new[]
            {
                ProductAttributeValue.FromText(L("نص", "Text")),
                ProductAttributeValue.FromNumber(12.345678m),
                ProductAttributeValue.FromBoolean(true),
                ProductAttributeValue.FromDate(new DateOnly(2026, 12, 20))
            };
            for (var i = 0; i < definitions.Length; i++)
                product.SetAttribute(definitions[i].Id, definitions[i].ValueType, null, new HashSet<Guid>(), values[i], i);
            db.Set<ProductAttributeDefinition>().AddRange(definitions);
            db.ProductCategories.Add(category);
            db.Products.Add(product);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            var stored = await db.Products.Include(x => x.Units).Include("_barcodes").Include("_unitConversions")
                .Include("_media").Include("_attributes").SingleAsync(x => x.Id == product.Id);
            Assert.Equal("ABC-001", Assert.Single(stored.GetBarcodes()).Value);
            Assert.Equal(12m, Assert.Single(stored.GetUnitConversions()).ConversionFactor);
            Assert.Equal(hash, Assert.Single(stored.GetMedia()).Sha256Hash.ToArray());
            Assert.Equal(values, stored.GetAttributes().OrderBy(x => x.DisplayOrder).Select(x => x.Value));
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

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
/// فاعل اختباري يوفّر هوية مستخدم مصادق عليه لاستخدامه أثناء حفظ بيانات التدقيق في اختبارات SQL Server.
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
/// ساعة اختبارية تعيد الوقت الحالي بتوقيت UTC لاستخدامها في بيانات التدقيق.
/// </summary>
    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
