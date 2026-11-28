using Central.Domain.ProductCatalog;
using Central.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace Central.SqlServer.IntegrationTests.ProductCatalog;

public sealed class BrandCountrySqlServerTests
{
    [Fact]
    public async Task Product_Should_Reference_Existing_Brand_And_Country_Without_Cascade_Delete()
    {
        var configuredConnectionString =
            Environment.GetEnvironmentVariable("SUPERMARKET_SQLSERVER_TEST_CONNECTION");

        Assert.False(
            string.IsNullOrWhiteSpace(configuredConnectionString),
            "SUPERMARKET_SQLSERVER_TEST_CONNECTION must point to an isolated SQL Server test instance.");

        var databaseName = $"SupermarketBrandCountryTests_{Guid.NewGuid():N}";
        var connectionString = new SqlConnectionStringBuilder(configuredConnectionString)
        {
            InitialCatalog = databaseName
        }.ConnectionString;

        var actor = new TestCurrentActor(Guid.NewGuid());
        var options = new DbContextOptionsBuilder<CentralDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var db = new CentralDbContext(options, actor, new TestClock());

        try
        {
            await db.Database.EnsureCreatedAsync();

            var category = ProductCategory.Create(null, "BRAND-TEST", "Brand test", null, 0);
            var brand = Brand.Create("AcMe", "Acme");
            var country = Country.Create("jo", "Jordan");

            db.ProductCategories.Add(category);
            db.Brands.Add(brand);
            db.Countries.Add(country);
            await db.SaveChangesAsync();

            var product = Product.Create(
                sku: "BRAND-COUNTRY-01",
                name: "Brand and country relationship test",
                categoryId: category.Id,
                brandId: brand.Id,
                countryOfOriginId: country.Id);

            db.Products.Add(product);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var storedProduct = await db.Products
                .AsNoTracking()
                .SingleAsync(x => x.Id == product.Id);

            Assert.Equal(brand.Id, storedProduct.BrandId);
            Assert.Equal(country.Id, storedProduct.CountryOfOriginId);

            db.Brands.Add(Brand.Create("acme", "Duplicate brand code"));
            var duplicateBrandException = await Assert.ThrowsAsync<DbUpdateException>(
                () => db.SaveChangesAsync());
            var duplicateBrandSqlException = Assert.IsType<SqlException>(duplicateBrandException.InnerException);
            Assert.Contains(duplicateBrandSqlException.Number, new[] { 2601, 2627 });

            db.ChangeTracker.Clear();
            db.Countries.Add(Country.Create("JO", "Duplicate country code"));
            var duplicateCountryException = await Assert.ThrowsAsync<DbUpdateException>(
                () => db.SaveChangesAsync());
            var duplicateCountrySqlException = Assert.IsType<SqlException>(duplicateCountryException.InnerException);
            Assert.Contains(duplicateCountrySqlException.Number, new[] { 2601, 2627 });

            var brandForeignKey = db.Model.FindEntityType(typeof(Product))!
                .GetForeignKeys()
                .Single(x => x.Properties.Any(p => p.Name == nameof(Product.BrandId)));
            var countryForeignKey = db.Model.FindEntityType(typeof(Product))!
                .GetForeignKeys()
                .Single(x => x.Properties.Any(p => p.Name == nameof(Product.CountryOfOriginId)));

            Assert.Equal(DeleteBehavior.Restrict, brandForeignKey.DeleteBehavior);
            Assert.Equal(DeleteBehavior.Restrict, countryForeignKey.DeleteBehavior);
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
        public string? DeviceId => "brand-country-integration-test";
        public bool IsAuthenticated => true;
    }

    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
