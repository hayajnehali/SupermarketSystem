using Central.Application.Organization.EmployeeAccounts.Requests;
using Central.Application.Organization.EmployeeAccounts.Services;
using Central.Application.Organization.EmployeeAccounts.Validators;
using Central.Application.Organization.EmployeeSessions.Requests;
using Central.Application.Organization.EmployeeSessions.Services;
using Central.Application.Organization.EmployeeSessions.Validators;
using Central.Application.Organization.InitialSetup.Requests;
using Central.Application.Organization.InitialSetup.Services;
using Central.Application.Organization.InitialSetup.Validators;
using Central.Application.ProductCatalog.Brands.Requests;
using Central.Application.ProductCatalog.Brands.Services;
using Central.Application.ProductCatalog.Brands.Validators;
using Central.Application.ProductCatalog.Countries.Requests;
using Central.Application.ProductCatalog.Countries.Services;
using Central.Application.ProductCatalog.Countries.Validators;
using Central.Application.ProductCatalog.ProductCategories.Requests;
using Central.Application.ProductCatalog.ProductCategories.Services;
using Central.Application.ProductCatalog.ProductCategories.Validators;
using Central.Application.ProductCatalog.Products.Requests;
using Central.Application.ProductCatalog.Products.Services;
using Central.Application.ProductCatalog.Products.Validators;
using Central.Application.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Central.Application;

/// <summary>
/// يجمع تسجيل خدمات طبقة Application الخاصة بالنظام المركزي في حاوية Dependency Injection.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddCentralApplication(this IServiceCollection services)
    {
        // Validators keep English text for logs; users see the messages that the API translates (TD-57).
        ValidatorOptions.Global.LanguageManager.Enabled = false;

        services.AddScoped<ProductService>();
        services.AddScoped<ProductCategoryService>();
        services.AddScoped<BrandService>();
        services.AddScoped<CountryService>();
        services.AddScoped<ProductReadService>();
        services.AddScoped<ProductCategoryReadService>();
        services.AddScoped<BrandReadService>();
        services.AddScoped<CountryReadService>();
        services.AddScoped<EmployeeSessionService>();
        services.AddScoped<EmployeeSessionReadService>();
        services.AddScoped<EmployeeAccountService>();
        services.AddScoped<InitialSetupService>();

        services.AddScoped<RequestValidator>();
        services.AddScoped<IValidator<CreateProductRequest>, CreateProductRequestValidator>();
        services.AddScoped<IValidator<UpdateProductRequest>, UpdateProductRequestValidator>();
        services.AddScoped<IValidator<ProductUnitRequest>, ProductUnitRequestValidator>();
        services.AddScoped<IValidator<ProductBarcodeRequest>, ProductBarcodeRequestValidator>();
        services.AddScoped<IValidator<ProductUnitConversionRequest>, ProductUnitConversionRequestValidator>();
        services.AddScoped<IValidator<ProductComponentRequest>, ProductComponentRequestValidator>();
        services.AddScoped<IValidator<EndEffectivePeriodRequest>, EndEffectivePeriodRequestValidator>();
        services.AddScoped<IValidator<CreateProductCategoryRequest>, CreateProductCategoryRequestValidator>();
        services.AddScoped<IValidator<UpdateProductCategoryRequest>, UpdateProductCategoryRequestValidator>();
        services.AddScoped<IValidator<CreateBrandRequest>, CreateBrandRequestValidator>();
        services.AddScoped<IValidator<UpdateBrandRequest>, UpdateBrandRequestValidator>();
        services.AddScoped<IValidator<CreateCountryRequest>, CreateCountryRequestValidator>();
        services.AddScoped<IValidator<UpdateCountryRequest>, UpdateCountryRequestValidator>();
        services.AddScoped<IValidator<SignInRequest>, SignInRequestValidator>();
        services.AddScoped<IValidator<ActiveBranchRequest>, ActiveBranchRequestValidator>();
        services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
        services.AddScoped<IValidator<InitialSetupRequest>, InitialSetupRequestValidator>();

        return services;
    }
}
