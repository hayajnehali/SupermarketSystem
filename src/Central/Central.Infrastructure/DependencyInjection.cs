using Central.Application.Abstractions;
using Central.Application.ProductCatalog.Interfaces;
using Central.Infrastructure.Execution;
using Central.Infrastructure.Persistence;
using Central.Infrastructure.Persistence.Repositories;
using Central.Infrastructure.ProductCatalog.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Operations;
using Supermarket.BuildingBlocks.Time;

namespace Central.Infrastructure;

/// <summary>
/// يجمع تسجيل خدمات ومكونات البنية التحتية الخاصة بـ Central، بما فيها DbContext والمستودعات والسياق التشغيلي والساعة.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddCentralInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CentralDatabase")
            ?? throw new InvalidOperationException("Connection string 'CentralDatabase' is required.");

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
        services.AddScoped<ICentralUnitOfWork>(provider => provider.GetRequiredService<CentralDbContext>());

        return services;
    }
}
