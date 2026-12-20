using Central.Domain.Procurement;
using Central.Domain.ProductCatalog;
using Central.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Domain.Shared.ValueObjects;
using Xunit;

namespace Central.SqlServer.IntegrationTests.Procurement;

/// <summary>
/// يتحقق من حفظ المورد وأبنائه واسترجاعهم في قاعدة اختبار مستقلة.
/// </summary>
public sealed class SupplierPersistenceSqlServerTests
{
    [Fact]
    public async Task Supplier_And_Children_Should_Roundtrip()
    {
        var connection = Environment.GetEnvironmentVariable("SUPERMARKET_SQLSERVER_TEST_CONNECTION");
        Assert.False(string.IsNullOrWhiteSpace(connection));
        var isolated = new SqlConnectionStringBuilder(connection) { InitialCatalog = $"SupermarketSupplierTests_{Guid.NewGuid():N}" }.ConnectionString;
        var actor = new TestActor();
        var options = new DbContextOptionsBuilder<CentralDbContext>().UseSqlServer(isolated).Options;
        await using var db = new CentralDbContext(options, actor, new TestClock());
        try
        {
            await db.Database.EnsureCreatedAsync();
            var category = ProductCategory.Create(null, "SUP-CAT", new LocalizedString("تصنيف", "Category"), null, 0);
            var product = Product.Create("SUP-SKU", new LocalizedString("منتج", "Product"), category.Id);
            product.AddUnit("EA", new LocalizedString("قطعة", "Piece"), ProductUnitKind.Piece, true, true, false, false, 0);
            var unit = Assert.Single(product.Units);
            var supplier = Supplier.Create("Supplier-01", "Supplier");
            var now = DateTime.UtcNow;
            supplier.AddContact("Contact", null, null, null, true);
            supplier.AddProductTerms(product.Id, now, null, "{\"schemaVersion\":1,\"terms\":{}}");
            supplier.AddProductPrice(product.Id, unit.Id, 12m, now);
            supplier.AddProductIdentifier(product.Id, unit.Id, "Code-01", "000123");
            supplier.AddReturnTerms(1, "{\"schemaVersion\":1,\"acceptedReasonCodes\":[1]}", 7, null, null, null, null, null, now, null, now, actor.UserId!.Value);
            db.ProductCategories.Add(category);
            db.Products.Add(product);
            db.Suppliers.Add(supplier);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            var stored = await db.Suppliers.Include(x => x.Contacts).Include(x => x.ProductTerms)
                .Include(x => x.ProductPrices).Include(x => x.ProductIdentifiers).Include(x => x.ReturnTerms)
                .SingleAsync(x => x.Id == supplier.Id);
            Assert.Equal("Supplier-01", stored.SupplierCode);
            Assert.True(Assert.Single(stored.Contacts).IsPrimary);
            Assert.Equal(product.Id, Assert.Single(stored.ProductTerms).ProductId);
            Assert.Equal(12m, Assert.Single(stored.ProductPrices).UnitPurchasePrice);
            Assert.Equal("000123", Assert.Single(stored.ProductIdentifiers).SupplierBarcode);
            Assert.Equal(7, Assert.Single(stored.ReturnTerms).ReturnWindowDays);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    /// <summary>
    /// يوفّر قيمة ثابتة لسجل تدقيق الاختبار.
    /// </summary>
    private sealed class TestActor : ICurrentActor
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public Guid? EmployeeId => null;
        public Guid? BranchId => null;
        public string? DeviceId => null;
        public bool IsAuthenticated => true;
    }

    /// <summary>
    /// يوفّر وقت الاختبار بتوقيت UTC.
    /// </summary>
    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
