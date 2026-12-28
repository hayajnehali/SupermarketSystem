using Branch.Application.Abstractions;
using Branch.Application.CentralConnection;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Infrastructure.CentralConnection;
using Branch.Infrastructure.Organization.AccessSnapshots.Repositories;
using Branch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Configuration;
using Supermarket.Infrastructure.Shared.Execution;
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

        services.AddOptions<CentralConnectionOptions>()
            .Bind(configuration.GetSection(CentralConnectionOptions.Section))
            .Validate(x => x.HasSafeAddress, "CentralConnection:BaseAddress must be an https address.")
            .Validate(x => !string.IsNullOrWhiteSpace(x.BranchKey), "CentralConnection:BranchKey is missing. Issue a key in Central and store it as a secret.");
        services.AddHttpClient<ICentralConnection, CentralConnectionClient>(http => http.Timeout = TimeSpan.FromSeconds(20));

        return services;
    }
}
