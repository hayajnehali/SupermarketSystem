using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.Inventory;
using Branch.Domain.Inventory.Stock;
using Branch.Domain.Procurement;
using Branch.Domain.Operations;
using Branch.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Infrastructure.Persistence;

/// <summary>
/// يمثّل حدّ الوصول إلى قاعدة بيانات الفرع، ويطبّق إعدادات تخزين مجاميع الفرع من طبقة البنية التحتية.
/// </summary>
public sealed class BranchDbContext(DbContextOptions<BranchDbContext> options, IClock clock)
    : DbContext(options), IBranchUnitOfWork
{
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<InventoryBalance> InventoryBalances => Set<InventoryBalance>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<PurchaseReceipt> PurchaseReceipts => Set<PurchaseReceipt>();
    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();
    public DbSet<ExpenseRequest> ExpenseRequests => Set<ExpenseRequest>();
    public DbSet<ExpenseExecution> ExpenseExecutions => Set<ExpenseExecution>();
    public DbSet<StockIncreaseRequest> StockIncreaseRequests => Set<StockIncreaseRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BranchDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyCreatedAt();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyCreatedAt();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyCreatedAt()
    {
        var now = clock.UtcNow.UtcDateTime;
        foreach (var entry in ChangeTracker.Entries<Warehouse>().Where(x => x.State == EntityState.Added))
            entry.Property<DateTime>("CreatedAtUtc").CurrentValue = now;
        foreach (var entry in ChangeTracker.Entries<ExpenseRequest>().Where(x => x.State == EntityState.Added))
            entry.Property<string>("CurrencyCode").CurrentValue = "JOD";
        foreach (var entry in ChangeTracker.Entries<ExpenseExecution>().Where(x => x.State == EntityState.Added))
            entry.Property<string>("CurrencyCode").CurrentValue = "JOD";
    }
}
