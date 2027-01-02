using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Execution;

namespace Branch.Infrastructure.Persistence;

/// <summary>
/// تستخدمه أداة dotnet-ef فقط لإنشاء migrations الفرع؛ لا يتصل بأي قاعدة بيانات.
/// </summary>
internal sealed class BranchDbContextFactory : IDesignTimeDbContextFactory<BranchDbContext>
{
    public BranchDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<BranchDbContext>().UseSqlServer().Options, new ServiceActor(Guid.NewGuid()), new SystemClock());
}
