using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Execution;

namespace Central.Infrastructure.Persistence;

/// <summary>
/// تستخدمه أداة dotnet-ef فقط لإنشاء migrations المركز؛ لا يتصل بأي قاعدة بيانات.
/// </summary>
internal sealed class CentralDbContextFactory : IDesignTimeDbContextFactory<CentralDbContext>
{
    public CentralDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<CentralDbContext>().UseSqlServer().Options, new ServiceActor(Guid.NewGuid()), new SystemClock());
}
