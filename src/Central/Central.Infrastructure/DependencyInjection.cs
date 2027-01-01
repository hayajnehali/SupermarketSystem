using Central.Application.Abstractions;
using Central.Application.Organization.BranchAccess.ReadServices;
using Central.Application.Organization.BranchConnections.ReadServices;
using Central.Application.Organization.BranchConnections.Repositories;
using Central.Application.Organization.Branches.ReadServices;
using Central.Application.Organization.Branches.Repositories;
using Central.Application.Organization.EmployeeAccounts.Credentials;
using Central.Application.Organization.Employees.ReadServices;
using Central.Application.Organization.Employees.Repositories;
using Central.Application.Organization.EmployeeSessions.ReadServices;
using Central.Application.Organization.EmployeeSessions.Repositories;
using Central.Application.Organization.Permissions.ReadServices;
using Central.Application.Organization.Permissions.Repositories;
using Central.Application.Organization.RegisteredDevices.ReadServices;
using Central.Application.Organization.RegisteredDevices.Repositories;
using Central.Application.Organization.Roles.ReadServices;
using Central.Application.Organization.Roles.Repositories;
using Central.Application.Organization.Security;
using Central.Application.Pricing.PriceVersions.ReadServices;
using Central.Application.Pricing.PriceVersions.Repositories;
using Central.Application.Pricing.SellingPrices.ReadServices;
using Central.Application.Procurement.BranchPurchaseReceipts.ReadServices;
using Central.Application.Procurement.BranchPurchaseReceipts.Repositories;
using Central.Application.Procurement.PurchaseOrders.ReadServices;
using Central.Application.Procurement.PurchaseOrders.Repositories;
using Central.Application.Procurement.PurchaseOrderSequences.Repositories;
using Central.Application.Procurement.PurchaseReceiptReviews.Repositories;
using Central.Application.Procurement.Suppliers.ReadServices;
using Central.Application.Procurement.Suppliers.Repositories;
using Central.Application.ProductCatalog.Brands.ReadServices;
using Central.Application.ProductCatalog.Brands.Repositories;
using Central.Application.ProductCatalog.Countries.ReadServices;
using Central.Application.ProductCatalog.Countries.Repositories;
using Central.Application.ProductCatalog.ProductCategories.ReadServices;
using Central.Application.ProductCatalog.ProductCategories.Repositories;
using Central.Application.ProductCatalog.Products.ReadServices;
using Central.Application.ProductCatalog.Products.Repositories;
using Central.Application.Sales.BranchCashierShifts.ReadServices;
using Central.Application.Sales.BranchCashierShifts.Repositories;
using Central.Application.Sales.BranchSalesInvoices.ReadServices;
using Central.Application.Sales.BranchSalesInvoices.Repositories;
using Central.Infrastructure.Execution;
using Central.Infrastructure.Identity;
using Central.Infrastructure.Organization.BranchAccess.ReadServices;
using Central.Infrastructure.Organization.BranchConnections.ReadServices;
using Central.Infrastructure.Organization.BranchConnections.Repositories;
using Central.Infrastructure.Organization.Branches.ReadServices;
using Central.Infrastructure.Organization.Branches.Repositories;
using Central.Infrastructure.Organization.Employees.ReadServices;
using Central.Infrastructure.Organization.Employees.Repositories;
using Central.Infrastructure.Organization.EmployeeSessions.ReadServices;
using Central.Infrastructure.Organization.EmployeeSessions.Repositories;
using Central.Infrastructure.Organization.Permissions.ReadServices;
using Central.Infrastructure.Organization.Permissions.Repositories;
using Central.Infrastructure.Organization.RegisteredDevices.ReadServices;
using Central.Infrastructure.Organization.RegisteredDevices.Repositories;
using Central.Infrastructure.Organization.Roles.ReadServices;
using Central.Infrastructure.Organization.Roles.Repositories;
using Central.Infrastructure.Persistence;
using Central.Infrastructure.Pricing.PriceVersions.ReadServices;
using Central.Infrastructure.Pricing.PriceVersions.Repositories;
using Central.Infrastructure.Pricing.SellingPrices.ReadServices;
using Central.Infrastructure.Procurement.BranchPurchaseReceipts.ReadServices;
using Central.Infrastructure.Procurement.BranchPurchaseReceipts.Repositories;
using Central.Infrastructure.Procurement.PurchaseOrders.ReadServices;
using Central.Infrastructure.Procurement.PurchaseOrders.Repositories;
using Central.Infrastructure.Procurement.PurchaseOrderSequences.Repositories;
using Central.Infrastructure.Procurement.PurchaseReceiptReviews.Repositories;
using Central.Infrastructure.Procurement.Suppliers.ReadServices;
using Central.Infrastructure.Procurement.Suppliers.Repositories;
using Central.Infrastructure.ProductCatalog.Brands.ReadServices;
using Central.Infrastructure.ProductCatalog.Brands.Repositories;
using Central.Infrastructure.ProductCatalog.Countries.ReadServices;
using Central.Infrastructure.ProductCatalog.Countries.Repositories;
using Central.Infrastructure.ProductCatalog.ProductCategories.ReadServices;
using Central.Infrastructure.ProductCatalog.ProductCategories.Repositories;
using Central.Infrastructure.ProductCatalog.Products.ReadServices;
using Central.Infrastructure.ProductCatalog.Products.Repositories;
using Central.Infrastructure.Sales.BranchCashierShifts.ReadServices;
using Central.Infrastructure.Sales.BranchCashierShifts.Repositories;
using Central.Infrastructure.Sales.BranchSalesInvoices.ReadServices;
using Central.Infrastructure.Sales.BranchSalesInvoices.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Operations;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Configuration;
using Supermarket.Infrastructure.Shared.Execution;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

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
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<CentralDbContext>());
        services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductCategoryRepository, ProductCategoryRepository>();
        services.AddScoped<IBrandRepository, BrandRepository>();
        services.AddScoped<ICountryRepository, CountryRepository>();
        services.AddScoped<IProductReadService, ProductReadService>();
        services.AddScoped<IProductChangeReadService, ProductChangeReadService>();
        services.AddScoped<IProductCategoryReadService, ProductCategoryReadService>();
        services.AddScoped<IBrandReadService, BrandReadService>();
        services.AddScoped<ICountryReadService, CountryReadService>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IEmployeeSessionRepository, EmployeeSessionRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IEmployeeSessionReadService, EmployeeSessionReadService>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IBranchReadService, BranchReadService>();
        services.AddScoped<IRoleReadService, RoleReadService>();
        services.AddScoped<IPermissionReadService, PermissionReadService>();
        services.AddScoped<IEmployeeReadService, EmployeeReadService>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<ISupplierReadService, SupplierReadService>();
        services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
        services.AddScoped<IPurchaseOrderSequenceRepository, PurchaseOrderSequenceRepository>();
        services.AddScoped<IPurchaseOrderReadService, PurchaseOrderReadService>();
        services.AddScoped<IPurchaseOrderChangeReadService, PurchaseOrderChangeReadService>();
        services.AddScoped<IBranchPurchaseReceiptRepository, BranchPurchaseReceiptRepository>();
        services.AddScoped<IBranchPurchaseReceiptReadService, BranchPurchaseReceiptReadService>();
        services.AddScoped<IPurchaseReceiptReviewRepository, PurchaseReceiptReviewRepository>();
        services.AddScoped<IBranchSalesInvoiceRepository, BranchSalesInvoiceRepository>();
        services.AddScoped<IBranchSalesInvoiceReadService, BranchSalesInvoiceReadService>();
        services.AddScoped<IBranchCashierShiftRepository, BranchCashierShiftRepository>();
        services.AddScoped<IBranchCashierShiftReadService, BranchCashierShiftReadService>();
        services.AddScoped<IPriceVersionRepository, PriceVersionRepository>();
        services.AddScoped<IPriceVersionReadService, PriceVersionReadService>();
        services.AddScoped<IPriceVersionChangeReadService, PriceVersionChangeReadService>();
        services.AddScoped<ISellingPriceReadService, SellingPriceReadService>();
        services.AddScoped<IBranchConnectionRepository, BranchConnectionRepository>();
        services.AddScoped<IBranchConnectionReadService, BranchConnectionReadService>();
        services.AddScoped<IRegisteredDeviceRepository, RegisteredDeviceRepository>();
        services.AddScoped<IRegisteredDeviceReadService, RegisteredDeviceReadService>();
        services.AddScoped<IBranchAccessReadService, BranchAccessReadService>();
        AddIdentity(services);
        services.AddScoped<ICentralUnitOfWork>(provider => provider.GetRequiredService<CentralDbContext>());

        return services;
    }

    private static void AddIdentity(IServiceCollection services)
    {
        services.AddIdentityCore<User>(options =>
        {
            // Length protects better than composition rules (TD-56).
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        });

        services.AddScoped<IUserStore<User>, UserStore>();
        services.AddScoped<IEmployeeCredentials, EmployeeCredentials>();
        services.AddScoped<ISecurityEventLog, SecurityEventLog>();
    }
}
