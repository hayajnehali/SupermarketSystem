using Central.Application.Abstractions;
using Central.Domain.ProductCatalog;
using Central.Domain.Procurement;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;

namespace Central.Infrastructure.Persistence;

/// <summary>
/// يمثّل حدّ الوصول إلى قاعدة بيانات النظام المركزي؛ يربط EF Core بكيانات الكتالوج ويطبّق بيانات التدقيق قبل حفظ التغييرات، كما ينفّذ ICentralUnitOfWork.
/// </summary>
public sealed class CentralDbContext(
    DbContextOptions<CentralDbContext> options,
    ICurrentActor currentActor,
    IClock clock)
    : DbContext(options), ICentralUnitOfWork
{
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductUnit> ProductUnits => Set<ProductUnit>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CentralDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAudit();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAudit();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyAudit()
    {
        var now = clock.UtcNow.UtcDateTime;

        foreach (var entry in ChangeTracker.Entries<ProductCategory>())
        {
            if (entry.State == EntityState.Added)
            {
                var actorId = RequireAuthenticatedActor();

                entry.Property<DateTime>("CreatedAtUtc").CurrentValue = now;
                entry.Property<Guid>("CreatedByUserId").CurrentValue = actorId;
            }
            else if (entry.State == EntityState.Modified)
            {
                var actorId = RequireAuthenticatedActor();

                entry.Property<DateTime?>("UpdatedAtUtc").CurrentValue = now;
                entry.Property<Guid?>("UpdatedByUserId").CurrentValue = actorId;
            }
        }

        foreach (var entry in ChangeTracker.Entries<Product>())
        {
            if (entry.State == EntityState.Added)
            {
                var actorId = RequireAuthenticatedActor();

                entry.Property<DateTime>("CreatedAtUtc").CurrentValue = now;
                entry.Property<Guid>("CreatedByUserId").CurrentValue = actorId;
            }
            else if (entry.State == EntityState.Modified)
            {
                var actorId = RequireAuthenticatedActor();

                entry.Property<DateTime?>("UpdatedAtUtc").CurrentValue = now;
                entry.Property<Guid?>("UpdatedByUserId").CurrentValue = actorId;

                if (entry.Property(x => x.Status).OriginalValue == ProductStatus.Active
                    && entry.Entity.Status == ProductStatus.Inactive)
                {
                    entry.Property<DateTime?>("DeactivatedAtUtc").CurrentValue = now;
                    entry.Property<Guid?>("DeactivatedByUserId").CurrentValue = actorId;
                }
            }
        }

        foreach (var entry in ChangeTracker.Entries<Brand>()
                     .Where(x => x.State == EntityState.Added))
        {
            entry.Property<DateTime>("CreatedAtUtc").CurrentValue = now;
        }

        foreach (var entry in ChangeTracker.Entries<ProductUnit>()
                     .Where(x => x.State == EntityState.Added))
        {
            entry.Property<DateTime>("CreatedAtUtc").CurrentValue = now;
        }

        foreach (var entry in ChangeTracker.Entries<ProductBarcode>()
                     .Where(x => x.State == EntityState.Added))
        {
            entry.Property<DateTime>("CreatedAtUtc").CurrentValue = now;
            entry.Property<Guid>("CreatedByUserId").CurrentValue = RequireAuthenticatedActor();
        }

        foreach (var entry in ChangeTracker.Entries<ProductMedia>()
                     .Where(x => x.State == EntityState.Added))
        {
            entry.Property<DateTime>("CreatedAtUtc").CurrentValue = now;
            entry.Property<Guid>("CreatedByUserId").CurrentValue = RequireAuthenticatedActor();
        }

        foreach (var entry in ChangeTracker.Entries<Supplier>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property<DateTime>("CreatedAtUtc").CurrentValue = now;
                entry.Property<Guid>("CreatedByUserId").CurrentValue = RequireAuthenticatedActor();
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property<DateTime?>("UpdatedAtUtc").CurrentValue = now;
                entry.Property<Guid?>("UpdatedByUserId").CurrentValue = RequireAuthenticatedActor();
            }
        }
        foreach (var entry in ChangeTracker.Entries<SupplierContact>().Where(x => x.State == EntityState.Added))
            entry.Property<DateTime>("CreatedAtUtc").CurrentValue = now;

    }

    private Guid RequireAuthenticatedActor()
    {
        if (!currentActor.IsAuthenticated || currentActor.UserId is not { } userId || userId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "An authenticated actor with a valid UserId is required for audited catalogue writes. " +
                "System-initiated writes must use an explicitly configured service actor.");
        }

        return userId;
    }
}
