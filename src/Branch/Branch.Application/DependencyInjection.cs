using Branch.Application.Organization.AccessSnapshots.Services;
using Branch.Application.Organization.Devices.Services;
using Branch.Application.Organization.EmployeeSessions.Services;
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
        return services;
    }
}
