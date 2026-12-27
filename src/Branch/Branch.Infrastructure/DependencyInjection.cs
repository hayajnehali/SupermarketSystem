using Branch.Application.Abstractions;
using Branch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Configuration;
using Supermarket.Infrastructure.Shared.Execution;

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

        return services;
    }
}
