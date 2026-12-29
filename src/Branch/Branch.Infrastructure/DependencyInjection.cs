using System.Net.Http.Headers;
using Branch.Application.Abstractions;
using Branch.Application.CentralConnection;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Organization.EmployeeSessions.ReadServices;
using Branch.Application.Organization.EmployeeSessions.Repositories;
using Branch.Application.Procurement.BranchPurchaseOrders.ReadServices;
using Branch.Application.Procurement.BranchPurchaseOrders.Repositories;
using Branch.Application.ProductCatalog.BranchProducts.ReadServices;
using Branch.Application.ProductCatalog.BranchProducts.Repositories;
using Branch.Application.Synchronization.SyncCheckpoints.Repositories;
using Branch.Application.Synchronization.SyncRejections.Repositories;
using Branch.Infrastructure.CentralConnection;
using Branch.Infrastructure.Organization.AccessSnapshots.Repositories;
using Branch.Infrastructure.Organization.EmployeeSessions.ReadServices;
using Branch.Infrastructure.Organization.EmployeeSessions.Repositories;
using Branch.Infrastructure.Persistence;
using Branch.Infrastructure.Procurement.BranchPurchaseOrders.ReadServices;
using Branch.Infrastructure.Procurement.BranchPurchaseOrders.Repositories;
using Branch.Infrastructure.ProductCatalog.BranchProducts.ReadServices;
using Branch.Infrastructure.ProductCatalog.BranchProducts.Repositories;
using Branch.Infrastructure.Synchronization.SyncCheckpoints.Repositories;
using Branch.Infrastructure.Synchronization.SyncRejections.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Contracts.Integration.BranchAccess;
using Supermarket.Infrastructure.Shared.Configuration;
using Supermarket.Infrastructure.Shared.Execution;
using Supermarket.Infrastructure.Shared.Http;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure;

/// <summary>
/// يجمع تسجيل خدمات البنية التحتية للفرع، بما فيها DbContext وسياق المستخدم الحالي والساعة.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddBranchInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetRequiredConnectionString("BranchDatabase");

        services.AddHttpContextAccessor();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICurrentActor, HttpCurrentActor>();

        services.AddDbContext<BranchDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IBranchUnitOfWork>(provider => provider.GetRequiredService<BranchDbContext>());

        // One scoped BaseRepository per aggregate type. All instances resolve the same scoped DbContext.
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<BranchDbContext>());
        services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
        services.AddScoped<IBranchAccessSnapshotRepository, BranchAccessSnapshotRepository>();
        services.AddScoped<IBranchEmployeeSessionRepository, BranchEmployeeSessionRepository>();
        services.AddScoped<IEmployeeSessionReadService, EmployeeSessionReadService>();
        services.AddScoped<ISyncCheckpointRepository, SyncCheckpointRepository>();
        services.AddScoped<ISyncRejectionRepository, SyncRejectionRepository>();
        services.AddScoped<IBranchProductRepository, BranchProductRepository>();
        services.AddScoped<IBranchProductReadService, BranchProductReadService>();
        services.AddScoped<IBranchPurchaseOrderRepository, BranchPurchaseOrderRepository>();
        services.AddScoped<IBranchPurchaseOrderReadService, BranchPurchaseOrderReadService>();

        services.AddOptions<CentralConnectionOptions>()
            .Bind(configuration.GetSection(CentralConnectionOptions.Section))
            .Validate(x => x.HasSafeAddress, "CentralConnection:BaseAddress must be an https address.")
            .Validate(x => !string.IsNullOrWhiteSpace(x.BranchKey), "CentralConnection:BranchKey is missing. Issue a key in Central and store it as a secret.")
            .Validate(x => x.Timeout > TimeSpan.Zero, "CentralConnection:Timeout must be greater than zero.");
        services.AddHttpClient<ApiClient>((provider, http) =>
        {
            var central = provider.GetRequiredService<IOptions<CentralConnectionOptions>>().Value;
            http.BaseAddress = central.BaseAddress;
            http.Timeout = central.Timeout;
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BranchSynchronizationApi.KeyScheme, central.BranchKey);
        });
        services.AddScoped<ICentralConnection, CentralConnectionClient>();

        return services;
    }
}
