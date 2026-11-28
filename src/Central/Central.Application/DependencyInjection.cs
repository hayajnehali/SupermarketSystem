using Central.Application.ProductCatalog.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Central.Application;

/// <summary>
/// يجمع تسجيل خدمات طبقة Application الخاصة بالنظام المركزي في حاوية Dependency Injection.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddCentralApplication(this IServiceCollection services)
    {
        services.AddScoped<ProductService>();
        services.AddScoped<ProductCategoryService>();
        services.AddScoped<BrandService>();
        services.AddScoped<CountryService>();
        return services;
    }
}
