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
/// اختبارات تكامل على SQL Server تتحقق من علاقات المنتج بالعلامة التجارية ودولة المنشأ، ومن قيود التفرّد وسلوك منع الحذف المتسلسل.
/// </summary>
public sealed class BrandCountrySqlServerTests
{
    [Fact]
    public async Task Product_Should_Reference_Existing_Brand_And_Country_Without_Cascade_Delete()
    {
        var configuredConnectionString = Environment.GetEnvironmentVariable("SUPERMARKET_SQLSERVER_TEST_CONNECTION");
        Assert.False(string.IsNullOrWhiteSpace(configuredConnectionString),
            "SUPERMARKET_SQLSERVER_TEST_CONNECTION must point to an isolated SQL Server test instance.");

        var databaseName = $"SupermarketBrandCountryTests_{Guid.NewGuid():N}";
        var connectionString = new SqlConnectionStringBuilder(configuredConnectionString) { InitialCatalog = databaseName }.ConnectionString;
        var actor = new TestCurrentActor(Guid.NewGuid());
        var options = new DbContextOptionsBuilder<CentralDbContext>().UseSqlServer(connectionString).Options;
        await using var db = new CentralDbContext(options, actor, new TestClock());

        try
        {
            await db.Database.EnsureCreatedAsync();
            var category = ProductCategory.Create(null, "BRAND-TEST", L("اختبار العلامة", "Brand test"), null, 0);
            var brand = Brand.Create("AcMe", L("أكمي", "Acme"));
            var country = Country.Create("jo", L("الأردن", "Jordan"));
            db.ProductCategories.Add(category);
            db.Brands.Add(brand);
            db.Countries.Add(country);
            await db.SaveChangesAsync();

            var product = Product.Create("BRAND-COUNTRY-01", L("اختبار العلاقة", "Brand and country relationship test"),
                category.Id, brand.Id, country.Id);
            db.Products.Add(product);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var storedProduct = await db.Products.AsNoTracking().SingleAsync(x => x.Id == product.Id);
            Assert.Equal(brand.Id, storedProduct.BrandId);
            Assert.Equal(country.Id, storedProduct.CountryOfOriginId);

            db.Brands.Add(Brand.Create("acme", L("علامة مكررة", "Duplicate brand code")));
            var duplicateBrandException = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            var duplicateBrandSqlException = Assert.IsType<SqlException>(duplicateBrandException.InnerException);
            Assert.Contains(duplicateBrandSqlException.Number, new[] { 2601, 2627 });

            db.ChangeTracker.Clear();
            db.Countries.Add(Country.Create("JO", L("دولة مكررة", "Duplicate country code")));
            var duplicateCountryException = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            var duplicateCountrySqlException = Assert.IsType<SqlException>(duplicateCountryException.InnerException);
            Assert.Contains(duplicateCountrySqlException.Number, new[] { 2601, 2627 });

            var brandForeignKey = db.Model.FindEntityType(typeof(Product))!.GetForeignKeys()
                .Single(x => x.Properties.Any(p => p.Name == nameof(Product.BrandId)));
            var countryForeignKey = db.Model.FindEntityType(typeof(Product))!.GetForeignKeys()
                .Single(x => x.Properties.Any(p => p.Name == nameof(Product.CountryOfOriginId)));
            Assert.Equal(DeleteBehavior.NoAction, brandForeignKey.DeleteBehavior);
            Assert.Equal(DeleteBehavior.NoAction, countryForeignKey.DeleteBehavior);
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
        public string? DeviceId => "brand-country-integration-test";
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
