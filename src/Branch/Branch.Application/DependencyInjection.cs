using Branch.Application.Organization.AccessSnapshots.Services;
using Branch.Application.Organization.Devices.Services;
using Branch.Application.Organization.EmployeeSessions.Services;
using Branch.Application.Procurement.BranchPurchaseOrders.Services;
using Branch.Application.ProductCatalog.BranchProducts.Services;
using Branch.Application.Synchronization.SyncCheckpoints.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Branch.Application;

/// <summary>
/// يجمع تسجيل خدمات طبقة Application الخاصة بالفرع في حاوية Dependency Injection.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddBranchApplication(this IServiceCollection services)
    {
        services.AddScoped<AccessSnapshotService>();
        services.AddScoped<DeviceActivationService>();
        services.AddScoped<EmployeeSessionService>();
        services.AddScoped<ChangeReceiver>();
        services.AddScoped<BranchProductSyncService>();
        services.AddScoped<BranchPurchaseOrderSyncService>();
        return services;
    }
}
