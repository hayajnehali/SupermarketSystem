using Central.Application.Abstractions;
using Central.Application.ProductCatalog.Brands.ReadServices;
using Central.Application.ProductCatalog.Brands.Repositories;
using Central.Application.ProductCatalog.Countries.ReadServices;
using Central.Application.ProductCatalog.Countries.Repositories;
using Central.Application.ProductCatalog.ProductCategories.ReadServices;
using Central.Application.ProductCatalog.ProductCategories.Repositories;
using Central.Application.ProductCatalog.Products.ReadServices;
using Central.Application.ProductCatalog.Products.Repositories;
using Central.Infrastructure.Execution;
using Central.Infrastructure.Persistence;
using Central.Infrastructure.Persistence.Repositories;
using Central.Infrastructure.ProductCatalog.Brands.ReadServices;
using Central.Infrastructure.ProductCatalog.Brands.Repositories;
using Central.Infrastructure.ProductCatalog.Countries.ReadServices;
using Central.Infrastructure.ProductCatalog.Countries.Repositories;
using Central.Infrastructure.ProductCatalog.ProductCategories.ReadServices;
using Central.Infrastructure.ProductCatalog.ProductCategories.Repositories;
using Central.Infrastructure.ProductCatalog.Products.ReadServices;
using Central.Infrastructure.ProductCatalog.Products.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Operations;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Configuration;
using Supermarket.Infrastructure.Shared.Execution;

namespace Central.Infrastructure;

/// <summary>
/// يجمع تسجيل خدمات البنية التحتية للنظام المركزي، بما فيها DbContext والمستودعات وسياق المنفّذ والساعة.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddCentralInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetRequiredConnectionString("CentralDatabase");

        services.AddHttpContextAccessor();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICurrentActor, HttpCurrentActor>();
        services.AddScoped<IOperationContext, HttpOperationContext>();

        services.AddDbContext<CentralDbContext>(options =>
            options.UseSqlServer(connectionString));

        // One scoped BaseRepository per aggregate type. All instances resolve the same scoped DbContext.
        services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductCategoryRepository, ProductCategoryRepository>();
        services.AddScoped<IBrandRepository, BrandRepository>();
        services.AddScoped<ICountryRepository, CountryRepository>();
        services.AddScoped<IProductReadService, ProductReadService>();
        services.AddScoped<IProductCategoryReadService, ProductCategoryReadService>();
        services.AddScoped<IBrandReadService, BrandReadService>();
        services.AddScoped<ICountryReadService, CountryReadService>();
        services.AddScoped<ICentralUnitOfWork>(provider => provider.GetRequiredService<CentralDbContext>());

        return services;
    }
}
